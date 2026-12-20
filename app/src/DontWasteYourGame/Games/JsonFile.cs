using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace DontWasteYourGame.Games;

/// <summary>Legge e scrive dati in un file JSON, senza perderli se qualcosa va storto.</summary>
public sealed class JsonFile<T>(string path, DataContractJsonSerializer? serializer = null) where T : new()
{
    private readonly DataContractJsonSerializer _serializer = serializer ?? new DataContractJsonSerializer(typeof(T));

    public T Load()
    {
        if (!File.Exists(path)) return new T();
        try
        {
            using var stream = File.OpenRead(path);
            return (T)_serializer.ReadObject(stream);
        }
        catch (SerializationException)
        {
            // Si conserva una copia del file rovinato, per poter recuperare i dati a mano.
            File.Copy(path, path + ".rovinato", overwrite: true);
            return new T();
        }
    }

    public void Save(T data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Si scrive a parte e poi si sostituisce: se manca la corrente i dati restano integri.
        var temporary = path + ".tmp";
        using (var stream = File.Create(temporary)) _serializer.WriteObject(stream, data);

        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }
}
