using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace DontWasteYourGame.Sources;

/// <summary>Un punto di un documento JSON. I campi mancanti risultano vuoti invece di dare errore.</summary>
public sealed class JsonValue
{
    private readonly object? _value;

    private JsonValue(object? value) => _value = value;

    public static JsonValue Parse(string json) =>
        new(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json));

    public JsonValue this[string name] =>
        new(_value is IDictionary<string, object> fields && fields.TryGetValue(name, out var field) ? field : null);

    public bool IsList => _value is object[];
    public IEnumerable<JsonValue> Items => (_value as object[] ?? []).Select(item => new JsonValue(item));
    public string? Text => _value as string;
    public int? Number => _value as int?;
}
