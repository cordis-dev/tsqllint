using Microsoft.SqlServer.TransactSql.ScriptDom;
using System;
using System.Collections.Generic;
using TSQLLint.Core.Interfaces;
using TSQLLint.Infrastructure.Rules.Common;

namespace TSQLLint.Infrastructure.Rules
{
    public class DataTypeLengthRule : BaseRuleVisitor, ISqlRule
    {
        private static readonly HashSet<SqlDataTypeOption> TextTypes = new()
        {
            SqlDataTypeOption.Char,
            SqlDataTypeOption.VarChar,
            SqlDataTypeOption.NVarChar,
            SqlDataTypeOption.NChar,
            SqlDataTypeOption.Binary,
            SqlDataTypeOption.VarBinary
        };

        private static readonly HashSet<SqlDataTypeOption> NumberTypes = new()
        {
            SqlDataTypeOption.Decimal,
            SqlDataTypeOption.Numeric
        };

        private readonly HashSet<DataTypeReference> conversionTargets = new();
        private readonly HashSet<DataTypeReference> identityTypes = new();

        public DataTypeLengthRule(Action<string, string, int, int> errorCallback)
            : base(errorCallback)
        {
        }

        public override string RULE_NAME => "data-type-length";

        public override string RULE_TEXT => "Data type length not specified";

        public override void Visit(CastCall node) => conversionTargets.Add(node.DataType);

        public override void Visit(ConvertCall node) => conversionTargets.Add(node.DataType);

        public override void Visit(TryCastCall node) => conversionTargets.Add(node.DataType);

        public override void Visit(TryConvertCall node) => conversionTargets.Add(node.DataType);

        public override void Visit(ColumnDefinition node)
        {
            if (node.IdentityOptions != null)
            {
                identityTypes.Add(node.DataType);
            }
        }

        public override void Visit(SqlDataTypeReference node)
        {
            if (node.Parameters.Count > 0 || conversionTargets.Contains(node))
            {
                return;
            }

            var name = node.SqlDataTypeOption.ToString().ToUpperInvariant();
            if (TextTypes.Contains(node.SqlDataTypeOption))
            {
                errorCallback(RULE_NAME, $"{name} without a length holds only 1 character", GetLineNumber(node), GetColumnNumber(node));
            }
            else if (NumberTypes.Contains(node.SqlDataTypeOption) && !identityTypes.Contains(node))
            {
                errorCallback(RULE_NAME, $"{name} without a precision is DECIMAL(18, 0), which drops all decimals", GetLineNumber(node), GetColumnNumber(node));
            }
        }

        protected override int GetColumnNumber(TSqlFragment node)
        {
            return node.FragmentLength + base.GetColumnNumber(node);
        }
    }
}
