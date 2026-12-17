using Microsoft.SqlServer.TransactSql.ScriptDom;
using System;
using System.Collections.Generic;
using System.Linq;
using TSQLLint.Core.Interfaces;
using TSQLLint.Infrastructure.Rules.Common;

namespace TSQLLint.Infrastructure.Rules
{
    public class InformationSchemaRule : BaseRuleVisitor, ISqlRule
    {
        private static readonly Dictionary<string, string> TruncatedColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ROUTINES"] = "ROUTINE_DEFINITION",
            ["VIEWS"] = "VIEW_DEFINITION",
            ["CHECK_CONSTRAINTS"] = "CHECK_CLAUSE"
        };

        public InformationSchemaRule(Action<string, string, int, int> errorCallback)
            : base(errorCallback)
        {
        }

        public override string RULE_NAME => "information-schema";

        public override string RULE_TEXT => "INFORMATION_SCHEMA definition columns stop at 4000 characters";

        public override void Visit(QuerySpecification node)
        {
            var query = new SameQueryVisitor(node);
            node.Accept(query);

            var truncatedColumns = query.Tables
                .Where(table => string.Equals(table.SchemaObject.SchemaIdentifier?.Value, "INFORMATION_SCHEMA", StringComparison.OrdinalIgnoreCase))
                .Select(table => TruncatedColumns.GetValueOrDefault(table.SchemaObject.BaseIdentifier.Value))
                .Where(column => column != null)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var column in query.Columns)
            {
                var name = column.MultiPartIdentifier?.Identifiers.Last().Value;
                if (name != null && truncatedColumns.Contains(name))
                {
                    errorCallback(RULE_NAME, $"{name} stops at 4000 characters; use OBJECT_DEFINITION() or sys.sql_modules", GetLineNumber(column), GetColumnNumber(column));
                }
            }
        }

        private class SameQueryVisitor : TSqlFragmentVisitor
        {
            private readonly QuerySpecification query;

            public SameQueryVisitor(QuerySpecification query)
            {
                this.query = query;
            }

            public List<NamedTableReference> Tables { get; } = new();

            public List<ColumnReferenceExpression> Columns { get; } = new();

            public override void ExplicitVisit(QuerySpecification node)
            {
                if (node == query)
                {
                    base.ExplicitVisit(node);
                }
            }

            public override void Visit(NamedTableReference node) => Tables.Add(node);

            public override void Visit(ColumnReferenceExpression node) => Columns.Add(node);
        }
    }
}
