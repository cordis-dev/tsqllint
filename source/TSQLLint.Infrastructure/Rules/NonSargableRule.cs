using Microsoft.SqlServer.TransactSql.ScriptDom;
using System;
using System.Collections.Generic;
using System.Linq;
using TSQLLint.Core.Interfaces;
using TSQLLint.Infrastructure.Rules.Common;

namespace TSQLLint.Infrastructure.Rules
{
    public class NonSargableRule : BaseRuleVisitor, ISqlRule
    {
        private static readonly HashSet<string> RewritableFunctions = new(StringComparer.OrdinalIgnoreCase)
        {
            "YEAR",
            "MONTH",
            "DAY",
            "DATEPART",
            "DATEADD",
            "DATEDIFF",
            "DATEDIFF_BIG",
            "EOMONTH",
            "DATETRUNC",
            "UPPER",
            "LOWER",
            "LTRIM",
            "RTRIM",
            "TRIM",
            "SUBSTRING",
            "ISNULL",
            "ABS",
            "FLOOR",
            "CEILING",
            "ROUND"
        };

        private static readonly HashSet<string> DatePartFunctions = new(StringComparer.OrdinalIgnoreCase)
        {
            "DATEADD",
            "DATEDIFF",
            "DATEDIFF_BIG",
            "DATENAME",
            "DATEPART",
            "DATETRUNC",
            "DATE_BUCKET"
        };

        private static readonly HashSet<string> SystemSchemas = new(StringComparer.OrdinalIgnoreCase) { "sys", "INFORMATION_SCHEMA" };

        private static readonly HashSet<string> TriggerTables = new(StringComparer.OrdinalIgnoreCase) { "inserted", "deleted" };

        public NonSargableRule(Action<string, string, int, int> errorCallback)
            : base(errorCallback)
        {
        }

        public override string RULE_NAME => "non-sargable";

        public override string RULE_TEXT => "A function around a filtered column stops SQL Server from using an index on it";

        public override void Visit(QuerySpecification node) => CheckFilters(node.FromClause, node.WhereClause, null);

        public override void Visit(UpdateSpecification node) => CheckFilters(node.FromClause, node.WhereClause, node.Target);

        public override void Visit(DeleteSpecification node) => CheckFilters(node.FromClause, node.WhereClause, node.Target);

        private void CheckFilters(FromClause fromClause, WhereClause whereClause, TableReference target)
        {
            var sources = new Sources(fromClause, target);
            var conditions = new List<BooleanExpression>();
            if (whereClause?.SearchCondition != null)
            {
                conditions.Add(whereClause.SearchCondition);
            }

            foreach (var table in fromClause?.TableReferences ?? Enumerable.Empty<TableReference>())
            {
                CollectJoinConditions(table, conditions);
            }

            foreach (var condition in conditions)
            {
                CheckCondition(condition, sources);
            }
        }

        private static void CollectJoinConditions(TableReference table, List<BooleanExpression> conditions)
        {
            switch (table)
            {
                case QualifiedJoin join:
                    conditions.Add(join.SearchCondition);
                    CollectJoinConditions(join.FirstTableReference, conditions);
                    CollectJoinConditions(join.SecondTableReference, conditions);
                    break;
                case JoinTableReference join:
                    CollectJoinConditions(join.FirstTableReference, conditions);
                    CollectJoinConditions(join.SecondTableReference, conditions);
                    break;
                case JoinParenthesisTableReference parenthesis:
                    CollectJoinConditions(parenthesis.Join, conditions);
                    break;
            }
        }

        private void CheckCondition(BooleanExpression condition, Sources sources)
        {
            switch (condition)
            {
                case BooleanBinaryExpression binary:
                    CheckCondition(binary.FirstExpression, sources);
                    CheckCondition(binary.SecondExpression, sources);
                    break;
                case BooleanParenthesisExpression parenthesis:
                    CheckCondition(parenthesis.Expression, sources);
                    break;
                case BooleanComparisonExpression comparison when !IsNotEqual(comparison.ComparisonType):
                    CheckOperand(comparison.FirstExpression, sources, comparison.SecondExpression);
                    CheckOperand(comparison.SecondExpression, sources, comparison.FirstExpression);
                    break;
                case LikePredicate like when !like.NotDefined:
                    CheckOperand(like.FirstExpression, sources, like.SecondExpression);
                    break;
                case InPredicate inPredicate when !inPredicate.NotDefined:
                    CheckOperand(inPredicate.Expression, sources, inPredicate.Values.ToArray());
                    break;
                case BooleanTernaryExpression between when between.TernaryExpressionType == BooleanTernaryExpressionType.Between:
                    CheckOperand(between.FirstExpression, sources, between.SecondExpression, between.ThirdExpression);
                    break;
                case BooleanIsNullExpression isNull:
                    CheckOperand(isNull.Expression, sources);
                    break;
            }
        }

        private static bool IsNotEqual(BooleanComparisonType type) =>
            type is BooleanComparisonType.NotEqualToBrackets or BooleanComparisonType.NotEqualToExclamation;

        private void CheckOperand(ScalarExpression operand, Sources sources, params ScalarExpression[] others)
        {
            while (operand is ParenthesisExpression parenthesis)
            {
                operand = parenthesis.Expression;
            }

            if (!IsFunction(operand) || others.Any(ContainsColumn))
            {
                return;
            }

            var column = SingleRewritableColumn(operand);
            if (column != null && !sources.IsUnindexed(column))
            {
                errorCallback(RULE_NAME, RULE_TEXT, GetLineNumber(operand), ColumnNumberCalculator.GetNodeColumnPosition(operand) + GetDynamicSqlColumnOffset(operand));
            }
        }

        private static ColumnReferenceExpression SingleRewritableColumn(ScalarExpression function)
        {
            var columns = new List<ColumnReferenceExpression>();
            if (!CollectRewritableColumns(function, columns) || columns.Count == 0)
            {
                return null;
            }

            var name = ColumnName(columns[0]);
            return columns.All(column => string.Equals(ColumnName(column), name, StringComparison.OrdinalIgnoreCase)) ? columns[0] : null;
        }

        private static bool CollectRewritableColumns(ScalarExpression function, List<ColumnReferenceExpression> columns)
        {
            switch (function)
            {
                case FunctionCall call when call.CallTarget == null && RewritableFunctions.Contains(call.FunctionName.Value):
                    if (IsSubstringFromLaterPosition(call))
                    {
                        return false;
                    }

                    var arguments = DatePartFunctions.Contains(call.FunctionName.Value) ? call.Parameters.Skip(1) : call.Parameters;
                    return arguments.All(argument => CollectArgumentColumns(argument, columns));
                case LeftFunctionCall left:
                    return left.Parameters.All(argument => CollectArgumentColumns(argument, columns));
                case CastCall cast when !IsDate(cast.DataType):
                    return CollectArgumentColumns(cast.Parameter, columns);
                case ConvertCall convert when !IsDate(convert.DataType):
                    return CollectArgumentColumns(convert.Parameter, columns) && (convert.Style == null || CollectArgumentColumns(convert.Style, columns));
                case CoalesceExpression coalesce:
                    return coalesce.Expressions.All(argument => CollectArgumentColumns(argument, columns));
                default:
                    return false;
            }
        }

        private static bool IsSubstringFromLaterPosition(FunctionCall call) =>
            string.Equals(call.FunctionName.Value, "SUBSTRING", StringComparison.OrdinalIgnoreCase)
            && !(call.Parameters.Count > 1 && call.Parameters[1] is IntegerLiteral { Value: "1" });

        private static bool IsDate(DataTypeReference dataType) =>
            dataType is SqlDataTypeReference { SqlDataTypeOption: SqlDataTypeOption.Date };

        private static bool CollectArgumentColumns(ScalarExpression argument, List<ColumnReferenceExpression> columns)
        {
            switch (argument)
            {
                case ColumnReferenceExpression column:
                    columns.Add(column);
                    return true;
                case ScalarSubquery:
                    return true;
                case ParenthesisExpression parenthesis:
                    return CollectArgumentColumns(parenthesis.Expression, columns);
                case BinaryExpression binary:
                    return CollectArgumentColumns(binary.FirstExpression, columns) && CollectArgumentColumns(binary.SecondExpression, columns);
                case UnaryExpression unary:
                    return CollectArgumentColumns(unary.Expression, columns);
                case var function when IsFunction(function):
                    return !ContainsColumn(function) || CollectRewritableColumns(function, columns);
                default:
                    return !ContainsColumn(argument);
            }
        }

        private static bool IsFunction(ScalarExpression expression) =>
            expression is FunctionCall or LeftFunctionCall or RightFunctionCall or CastCall or ConvertCall
                or TryCastCall or TryConvertCall or ParseCall or TryParseCall or CoalesceExpression or NullIfExpression or IIfCall;

        private static bool ContainsColumn(TSqlFragment fragment)
        {
            var visitor = new ColumnReferenceVisitor();
            fragment.Accept(visitor);
            return visitor.ColumnReferenceFound;
        }

        private static string ColumnName(ColumnReferenceExpression column) =>
            column.MultiPartIdentifier == null ? string.Empty : string.Join(".", column.MultiPartIdentifier.Identifiers.Select(identifier => identifier.Value));

        private class Sources
        {
            private readonly Dictionary<string, bool> unindexedByName = new(StringComparer.OrdinalIgnoreCase);
            private readonly bool onlySourceUnindexed;

            public Sources(FromClause fromClause, TableReference target)
            {
                var all = new List<bool>();
                foreach (var table in fromClause?.TableReferences ?? Enumerable.Empty<TableReference>())
                {
                    Collect(table, all);
                }

                if (fromClause == null && target != null)
                {
                    Collect(target, all);
                }
                else if (target is NamedTableReference named)
                {
                    unindexedByName.TryAdd(named.SchemaObject.BaseIdentifier.Value, IsUnindexed(named.SchemaObject));
                }

                onlySourceUnindexed = all.Count == 1 && all[0];
            }

            public bool IsUnindexed(ColumnReferenceExpression column)
            {
                var identifiers = column.MultiPartIdentifier?.Identifiers;
                if (identifiers == null || identifiers.Count < 2)
                {
                    return onlySourceUnindexed;
                }

                return unindexedByName.GetValueOrDefault(identifiers[identifiers.Count - 2].Value);
            }

            private void Collect(TableReference table, List<bool> all)
            {
                switch (table)
                {
                    case JoinTableReference join:
                        Collect(join.FirstTableReference, all);
                        Collect(join.SecondTableReference, all);
                        break;
                    case JoinParenthesisTableReference parenthesis:
                        Collect(parenthesis.Join, all);
                        break;
                    case NamedTableReference named:
                        Add(IsUnindexed(named.SchemaObject), all, named.Alias?.Value, named.SchemaObject.BaseIdentifier.Value);
                        break;
                    case VariableTableReference variable:
                        Add(true, all, variable.Alias?.Value, variable.Variable.Name);
                        break;
                    case TableReferenceWithAlias withAlias:
                        Add(IsTableFunction(withAlias), all, withAlias.Alias?.Value);
                        break;
                }
            }

            private void Add(bool unindexed, List<bool> all, params string[] names)
            {
                foreach (var name in names.Where(name => name != null))
                {
                    unindexedByName[name] = unindexed;
                }

                all.Add(unindexed);
            }

            private static bool IsTableFunction(TableReference table) =>
                table is SchemaObjectFunctionTableReference or GlobalFunctionTableReference or BuiltInFunctionTableReference
                    or OpenJsonTableReference or OpenXmlTableReference or OpenRowsetTableReference or OpenQueryTableReference;

            private static bool IsUnindexed(SchemaObjectName name)
            {
                if (name.SchemaIdentifier != null)
                {
                    return SystemSchemas.Contains(name.SchemaIdentifier.Value);
                }

                var baseName = name.BaseIdentifier.Value;
                return baseName.StartsWith('#') || (name.DatabaseIdentifier == null && TriggerTables.Contains(baseName));
            }
        }

        private class ColumnReferenceVisitor : TSqlFragmentVisitor
        {
            private readonly HashSet<TSqlFragment> datePartPseudoColumns = new();

            public bool ColumnReferenceFound { get; private set; }

            public override void ExplicitVisit(ScalarSubquery node)
            {
            }

            public override void Visit(FunctionCall node)
            {
                if (DatePartFunctions.Contains(node.FunctionName.Value) && node.Parameters.Count > 0)
                {
                    datePartPseudoColumns.Add(node.Parameters[0]);
                }
            }

            public override void Visit(ColumnReferenceExpression node)
            {
                if (!datePartPseudoColumns.Contains(node))
                {
                    ColumnReferenceFound = true;
                }
            }
        }
    }
}
