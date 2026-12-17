using System.Collections.Generic;
using NUnit.Framework;
using TSQLLint.Infrastructure.Rules;
using TSQLLint.Infrastructure.Rules.RuleViolations;

namespace TSQLLint.Tests.UnitTests.LintingRules
{
    public class InformationSchemaRuleTests
    {
        private const string RuleName = "information-schema";

        private static readonly object[] TestCases =
        {
            new object[]
            {
                "information-schema-no-error", new List<RuleViolation>()
            },
            new object[]
            {
                "information-schema-one-error", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 60)
                }
            },
            new object[]
            {
                "information-schema-two-errors", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 8),
                    new RuleViolation(RuleName, 2, 8)
                }
            },
            new object[]
            {
                "information-schema-one-error-mixed-state", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 3, 8)
                }
            }
        };

        private static readonly object[] DynamicSqlTestCases =
        {
            new object[]
            {
                @"EXEC('SELECT ROUTINE_DEFINITION FROM SomeDatabase.INFORMATION_SCHEMA.ROUTINES;');",
                new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 14)
                }
            },
            new object[]
            {
                @"EXEC('
                    SELECT ROUTINE_DEFINITION FROM SomeDatabase.INFORMATION_SCHEMA.ROUTINES;');",
                new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 2, 28)
                }
            }
        };

        [TestCaseSource(nameof(TestCases))]
        public void TestRule(string testFileName, List<RuleViolation> expectedRuleViolations)
        {
            RulesTestHelper.RunRulesTest(RuleName, testFileName, typeof(InformationSchemaRule), expectedRuleViolations);
        }

        [TestCaseSource(nameof(DynamicSqlTestCases))]
        public void TestRuleWithDynamicSql(string sql, List<RuleViolation> expectedVioalations)
        {
            RulesTestHelper.RunDynamicSQLRulesTest(typeof(InformationSchemaRule), sql, expectedVioalations);
        }
    }
}
