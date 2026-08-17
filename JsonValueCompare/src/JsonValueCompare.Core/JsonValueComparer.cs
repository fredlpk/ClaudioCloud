using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace JsonValueCompare.Core
{
    /// <summary>
    /// Compares two JSON documents by value only. Attribute/key names, nesting shape,
    /// object vs. array container, and array order are all ignored: every leaf (scalar)
    /// value found in <c>jsonA</c> must be matched to an equal, not-yet-used leaf value
    /// somewhere in <c>jsonB</c>, wherever it happens to live.
    /// </summary>
    public static class JsonValueComparer
    {
        public sealed class ComparisonResult
        {
            public bool IsMatch { get; internal set; }
            public IReadOnlyList<string> MissingValues { get; internal set; }
        }

        /// <param name="jsonA">Source JSON - the data that must be found in <paramref name="jsonB"/>.</param>
        /// <param name="jsonB">Target JSON - searched for every value from <paramref name="jsonA"/>.</param>
        /// <param name="caseSensitive">Whether string values are compared case sensitively.</param>
        /// <param name="looseTypeMatch">
        /// When true, values are compared by their textual representation, so number <c>5</c>
        /// matches text <c>"5"</c> and boolean <c>true</c> matches text <c>"true"</c>. Useful
        /// when a mapping intentionally changes a field's data type (e.g. a decimal ID becomes
        /// a text ID in the target structure).
        /// </param>
        /// <param name="ignoreOccurrenceCount">
        /// When false (default), a value repeated N times in A must appear at least N times in
        /// B - e.g. if two different A fields both hold "Lisbon" but B only has one "Lisbon",
        /// that is reported as missing, since one of A's data points did not make it across.
        /// When true, only distinct value membership is checked, regardless of how many times
        /// each side repeats it.
        /// </param>
        public static ComparisonResult CompareValues(
            string jsonA,
            string jsonB,
            bool caseSensitive = true,
            bool looseTypeMatch = false,
            bool ignoreOccurrenceCount = false)
        {
            if (jsonA == null) throw new ArgumentNullException(nameof(jsonA));
            if (jsonB == null) throw new ArgumentNullException(nameof(jsonB));

            JToken tokenA = JToken.Parse(jsonA);
            JToken tokenB = JToken.Parse(jsonB);

            var valuesA = new List<JValue>();
            var valuesB = new List<JValue>();
            FlattenLeafValues(tokenA, valuesA);
            FlattenLeafValues(tokenB, valuesB);

            // Multiset of every comparable value available on the B side.
            var availableInB = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (JValue value in valuesB)
            {
                string key = CanonicalKey(value, caseSensitive, looseTypeMatch);
                if (key == null) continue; // JSON null - not a value to satisfy
                availableInB.TryGetValue(key, out int count);
                availableInB[key] = count + 1;
            }

            var missing = new List<string>();
            foreach (JValue value in valuesA)
            {
                string key = CanonicalKey(value, caseSensitive, looseTypeMatch);
                if (key == null) continue; // JSON null in A carries no data to check

                availableInB.TryGetValue(key, out int available);
                if (available > 0)
                {
                    if (!ignoreOccurrenceCount)
                        availableInB[key] = available - 1;
                }
                else
                {
                    missing.Add(DisplayValue(value));
                }
            }

            return new ComparisonResult
            {
                IsMatch = missing.Count == 0,
                MissingValues = missing
            };
        }

        private static void FlattenLeafValues(JToken token, List<JValue> results)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    foreach (JProperty property in ((JObject)token).Properties())
                        FlattenLeafValues(property.Value, results);
                    break;

                case JTokenType.Array:
                    foreach (JToken item in (JArray)token)
                        FlattenLeafValues(item, results);
                    break;

                case JTokenType.Null:
                case JTokenType.Undefined:
                    break; // absence of data, not a value that needs matching

                default:
                    results.Add((JValue)token);
                    break;
            }
        }

        private static string CanonicalKey(JValue value, bool caseSensitive, bool looseTypeMatch)
        {
            if (value.Type == JTokenType.Null || value.Type == JTokenType.Undefined)
                return null;

            string typeTag;
            string text;

            switch (value.Type)
            {
                case JTokenType.Integer:
                case JTokenType.Float:
                    // Normalize so 5, 5.0 and 5.00 all compare equal.
                    typeTag = looseTypeMatch ? "scalar" : "number";
                    text = value.Value<decimal>().ToString("G29", CultureInfo.InvariantCulture);
                    break;

                case JTokenType.Boolean:
                    typeTag = looseTypeMatch ? "scalar" : "boolean";
                    text = value.Value<bool>() ? "true" : "false";
                    break;

                case JTokenType.Date:
                    typeTag = looseTypeMatch ? "scalar" : "date";
                    text = value.Value<DateTime>().ToString("o", CultureInfo.InvariantCulture);
                    break;

                default: // String, Guid, Uri, TimeSpan, Bytes, ...
                    typeTag = looseTypeMatch ? "scalar" : "string";
                    text = value.ToString(CultureInfo.InvariantCulture);
                    break;
            }

            if (!caseSensitive)
                text = text.ToUpperInvariant();

            // Type tag keeps e.g. number 5 and string "5" apart unless looseTypeMatch
            // collapses every type tag to the same "scalar" bucket.
            return typeTag + "\u0001" + text;
        }

        private static string DisplayValue(JValue value)
        {
            return value.Type == JTokenType.String
                ? value.Value<string>()
                : value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
