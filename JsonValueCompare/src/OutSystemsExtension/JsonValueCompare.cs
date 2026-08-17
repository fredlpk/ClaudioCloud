// ---------------------------------------------------------------------------
// This file is NOT a standalone buildable project. It shows what to paste into
// the extension file that Integration Studio itself generates when you create
// the "JsonValueCompare" extension and add the "CompareJsonValues" action (see
// ../../README.md for exact steps and parameter names/types).
//
// Integration Studio owns the class declaration and the method *signature* -
// do not hand-edit those or the round-trip with Integration Studio breaks.
// Only replace the body of the generated MssCompareJsonValues stub with the
// body shown below, and add the "using" directives at the top of the file.
//
// The generated method name/parameter naming convention (Mss<ActionName>,
// ss<ParameterName>) is documented by OutSystems here:
// https://success.outsystems.com/documentation/11/integration_with_external_systems/extend_logic_with_your_own_code/getting_started/extension_source_files/
// ---------------------------------------------------------------------------

using System;
using Newtonsoft.Json;
using JsonValueCompare.Core;

namespace JsonValueCompare
{
    public class JsonValueCompare
    {
        public void MssCompareJsonValues(
            string ssJsonA,
            string ssJsonB,
            bool ssCaseSensitive,
            bool ssLooseTypeMatch,
            bool ssIgnoreOccurrenceCount,
            out bool ssIsMatch,
            out string ssMissingValues,
            out int ssMissingCount,
            out string ssErrorMessage)
        {
            ssIsMatch = false;
            ssMissingValues = "[]";
            ssMissingCount = 0;
            ssErrorMessage = "";

            try
            {
                JsonValueComparer.ComparisonResult result = JsonValueComparer.CompareValues(
                    ssJsonA,
                    ssJsonB,
                    ssCaseSensitive,
                    ssLooseTypeMatch,
                    ssIgnoreOccurrenceCount);

                ssIsMatch = result.IsMatch;
                ssMissingValues = JsonConvert.SerializeObject(result.MissingValues);
                ssMissingCount = result.MissingValues.Count;
            }
            catch (Exception ex)
            {
                // Malformed JsonA/JsonB (or a pathological number Json.NET can't convert
                // to decimal) lands here instead of throwing out into the OutSystems flow,
                // so the caller can branch on ErrorMessage instead of needing an
                // Exception Handler.
                ssErrorMessage = ex.Message;
            }
        }
    }
}
