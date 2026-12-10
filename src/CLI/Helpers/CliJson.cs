/*
 * Copyright (c) 2025, Firely, NCQA and contributors
 * See the file CONTRIBUTORS for details.
 *
 * This file is licensed under the BSD 3-Clause license
 * available at https://raw.githubusercontent.com/FirelyTeam/firely-cql-sdk/main/LICENSE
 */

using System.Text.Json.Serialization;
using Hl7.Cql.Fhir.Serialization.Extensions;
using Hl7.Cql.Primitives;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;

namespace CLI.Helpers;

/// <summary>
/// The JSON settings for everything the CLI writes: the console and both output file formats.
/// </summary>
internal static class CliJson
{
    /// <summary>
    /// Writes FHIR resources and types as FHIR JSON, CQL tuples as objects named by their CQL elements,
    /// a FHIR primitive outside a resource as its plain value (<c>"final"</c> rather than <c>{"value":"final"}</c>),
    /// and CQL dates and times as their CQL string, e.g. <c>2023-03-10T08:30:00Z</c>.
    /// Without the tuple converter, a tuple is a C# <see cref="ValueTuple"/> whose fields JSON skips, so it comes out as <c>{}</c>.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions()
                      .ForFhir(ModelInfo.ModelInspector)
                      .AddCqlTupleDeserializationSupport();
        // Ahead of the FHIR converter, which would otherwise write a lone primitive as an object.
        options.Converters.Insert(0, new FhirPrimitiveJsonConverterFactory());
        options.Converters.Add(new ToStringJsonConverter<CqlDate>());
        options.Converters.Add(new ToStringJsonConverter<CqlDateTime>());
        options.Converters.Add(new ToStringJsonConverter<CqlTime>());
        return options;
    }

    public static string Serialize(object? value) => JsonSerializer.Serialize(value, Options);

    /// <summary>Writes a FHIR primitive as its value; resources and complex types keep the FHIR converter.</summary>
    private sealed class FhirPrimitiveJsonConverterFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsAssignableTo(typeof(PrimitiveType));

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(typeof(FhirPrimitiveJsonConverter<>).MakeGenericType(typeToConvert))!;
    }

    private sealed class FhirPrimitiveJsonConverter<T> : JsonConverter<T> where T : PrimitiveType
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException($"The CLI does not read {typeof(T).Name} from JSON.");

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.ObjectValue, options);
    }

    /// <summary>Writes a value as its <see cref="object.ToString"/>; the CLI only writes JSON, never reads it.</summary>
    private sealed class ToStringJsonConverter<T> : JsonConverter<T> where T : class
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException($"The CLI does not read {typeof(T).Name} from JSON.");

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
