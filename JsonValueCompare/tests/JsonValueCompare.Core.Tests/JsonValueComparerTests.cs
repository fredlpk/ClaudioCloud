using JsonValueCompare.Core;
using Xunit;

namespace JsonValueCompare.Core.Tests
{
    public class JsonValueComparerTests
    {
        [Fact]
        public void IdenticalJson_Matches()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"name\":\"John\",\"age\":30}",
                "{\"name\":\"John\",\"age\":30}");

            Assert.True(result.IsMatch);
            Assert.Empty(result.MissingValues);
        }

        [Fact]
        public void TargetSuperset_Matches()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"name\":\"John\",\"age\":30}",
                "{\"name\":\"John\",\"age\":30,\"country\":\"PT\"}");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void RenamedAndRestructuredAttributes_StillMatchByValue()
        {
            // This is the core requirement: attribute names and shape differ completely
            // between A and B, but every value from A is still present somewhere in B.
            var result = JsonValueComparer.CompareValues(
                "{\"firstName\":\"John\",\"yearsOld\":30}",
                "{\"customer\":{\"fullName\":\"John\",\"currentAge\":30}}");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void RestructuredNestingAndArrays_StillMatch()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"customer\":{\"name\":\"John\",\"tags\":[\"vip\",\"new\"]}}",
                "[{\"label\":\"vip\"},{\"label\":\"new\"},{\"who\":\"John\"}]");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void MissingValue_IsReported()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"name\":\"John\",\"age\":30}",
                "{\"name\":\"John\"}");

            Assert.False(result.IsMatch);
            Assert.Contains("30", result.MissingValues);
        }

        [Fact]
        public void DuplicateValueCollapsedInB_FailsByDefault()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"billingCity\":\"Lisbon\",\"shippingCity\":\"Lisbon\"}",
                "{\"city\":\"Lisbon\"}");

            Assert.False(result.IsMatch);
        }

        [Fact]
        public void DuplicateValueCollapsedInB_PassesWhenIgnoringOccurrenceCount()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"billingCity\":\"Lisbon\",\"shippingCity\":\"Lisbon\"}",
                "{\"city\":\"Lisbon\"}",
                ignoreOccurrenceCount: true);

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void TypeMismatch_FailsByDefault()
        {
            var result = JsonValueComparer.CompareValues("{\"id\":5}", "{\"id\":\"5\"}");

            Assert.False(result.IsMatch);
        }

        [Fact]
        public void TypeMismatch_PassesWithLooseTypeMatch()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"id\":5}", "{\"id\":\"5\"}", looseTypeMatch: true);

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void CaseDifference_FailsByDefault()
        {
            var result = JsonValueComparer.CompareValues("{\"name\":\"John\"}", "{\"name\":\"john\"}");

            Assert.False(result.IsMatch);
        }

        [Fact]
        public void CaseDifference_PassesWhenCaseInsensitive()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"name\":\"John\"}", "{\"name\":\"john\"}", caseSensitive: false);

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void NullInA_IsIgnored()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"name\":\"John\",\"middleName\":null}",
                "{\"name\":\"John\"}");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void NumberFormatting_IsNormalized()
        {
            var result = JsonValueComparer.CompareValues(
                "{\"amount\":5.0}", "{\"amount\":5}");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void EmptyA_TriviallyMatches()
        {
            var result = JsonValueComparer.CompareValues("{}", "{\"name\":\"John\"}");

            Assert.True(result.IsMatch);
        }

        [Fact]
        public void EmptyB_FailsWhenAHasData()
        {
            var result = JsonValueComparer.CompareValues("{\"name\":\"John\"}", "{}");

            Assert.False(result.IsMatch);
        }
    }
}
