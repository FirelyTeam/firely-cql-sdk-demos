/*
 * Copyright (c) 2025, Firely, NCQA and contributors
 * See the file CONTRIBUTORS for details.
 *
 * This file is licensed under the BSD 3-Clause license
 * available at https://raw.githubusercontent.com/FirelyTeam/firely-cql-sdk/main/LICENSE
 */

using CLI.Helpers;
using CoreTests;
using Hl7.Cql.Fhir;

namespace Test
{
    /// <summary>
    /// The CLI's JSON output, for the console and both output file formats.
    /// </summary>
    [TestClass]
    public class CliJsonTest
    {
        [TestMethod]
        public void Tuples_are_written_with_their_cql_element_names()
        {
            var input = LibrarySetsDirs.Demo.InputDir.FullName;
            var patientDir = Path.Combine(input, "tests", "ColorectalCancerScreeningsFHIR", "test");
            var bundle = ResourceHelper.LoadBundle(Path.Combine(patientDir, "test.json"));
            var parameters = ResourceHelper.LoadInputParameters(Path.Combine(patientDir, "InputParameters.json"));
            var valueSets = ResourceHelper.LoadValueSets(new DirectoryInfo(Path.Combine(input, "vocabulary", "ValueSet")));
            var context = FhirCqlContext.ForBundle(bundle, parameters, valueSets);

            var tuples = ColorectalCancerScreeningsFHIR_0_0_003.Instance
                .Fecal_Occult_Blood_Test_Display_Date__Result__Category__Status(context);

            Assert.AreEqual(
                """[{"occultDate":"2023-03-10T08:30:00Z","occultResult":null,"occultCategoryCode":["laboratory"],"occultStatus":{"value":"final"}},"""
                + """{"occultDate":"2023-02-10T08:30:00Z","occultResult":null,"occultCategoryCode":["laboratory"],"occultStatus":{"value":"final"}}]""",
                CliJson.Serialize(tuples));
        }
    }
}
