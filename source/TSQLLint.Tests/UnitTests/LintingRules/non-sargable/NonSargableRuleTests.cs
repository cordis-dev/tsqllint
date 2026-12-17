using System;
using System.Collections.Generic;
using NUnit.Framework;
using TSQLLint.Infrastructure.Rules;
using TSQLLint.Infrastructure.Rules.RuleViolations;

namespace TSQLLint.Tests.UnitTests.LintingRules
{
    public class NonSargableRuleTests
    {
        private const string RuleName = "non-sargable";

        private static readonly object[] TestCases =
        {
            new object[]
            {
                "non-sargable-no-error", new List<RuleViolation>()
            },
            new object[]
            {
                "non-sargable-no-error-function-in-inner-join", new List<RuleViolation>()
            },
            new object[]
            {
                // issue #325: nested built-in date functions produce datepart
                // pseudo-columns (MONTH, DAY, ...) that must not be counted as
                // genuine column references and flagged as non-sargable.
                "non-sargable-nested-datetime-no-error", new List<RuleViolation>()
            },
            new object[]
            {
                "non-sargable-one-error-where-clause", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 25)
                }
            },
            new object[]
            {
                "non-sargable-one-error-join-table", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 2, 19)
                }
            },
            new object[]
            {
                "non-sargable-multi-error", new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 37),
                    new RuleViolation(RuleName, 2, 25),
                    new RuleViolation(RuleName, 3, 28),
                    new RuleViolation(RuleName, 4, 25),
                    new RuleViolation(RuleName, 5, 25),
                    new RuleViolation(RuleName, 6, 28),
                    new RuleViolation(RuleName, 7, 28),
                    new RuleViolation(RuleName, 8, 34),
                    new RuleViolation(RuleName, 9, 28),
                    new RuleViolation(RuleName, 10, 28),
                    new RuleViolation(RuleName, 11, 28),
                    new RuleViolation(RuleName, 12, 28),
                    new RuleViolation(RuleName, 13, 33),
                    new RuleViolation(RuleName, 14, 23),
                    new RuleViolation(RuleName, 15, 137),
                    new RuleViolation(RuleName, 16, 58),
                    new RuleViolation(RuleName, 18, 11)
                }
            }
        };

        private static readonly object[] DynamicSqlTestCases =
        {
            new object[]
            {
                @"EXEC('SELECT * FROM Foo WHERE UPPER(Foo.name) = ''FOO'';');",
                new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 1, 31),
                }
            },
            new object[]
            {
                @"EXEC('SELECT *
                        FROM Foo
                        WHERE UPPER(Foo.name) = ''FOO'';');",
                new List<RuleViolation>
                {
                    new RuleViolation(RuleName, 3, 31),
                }
            }
        };

        [TestCaseSource(nameof(TestCases))]
        public void TestRule(string testFileName, List<RuleViolation> expectedRuleViolations)
        {
            RulesTestHelper.RunRulesTest(RuleName, testFileName, typeof(NonSargableRule), expectedRuleViolations);
        }

        [TestCaseSource(nameof(DynamicSqlTestCases))]
        public void TestRuleWithDynamicSql(string sql, List<RuleViolation> expectedVioalations)
        {
            RulesTestHelper.RunDynamicSQLRulesTest(typeof(NonSargableRule), sql, expectedVioalations);
        }
    }
}
