using System.Text;

namespace ActionTrack.Core.Notes;

/// <summary>Either the text of a note, or the reason it cannot be read as one. Exactly one of the two is set.</summary>
public sealed record NoteReadResult(string? Text, string? SkipReason)
{
    public static NoteReadResult Readable(string text) => new(text, null);

    public static NoteReadResult Skipped(string reason) => new(null, reason);
}

/// <summary>Reads a note file as UTF-8 text and refuses empty, binary or undecodable files (REQ-ING-2).</summary>
public static class NoteReader
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static NoteReadResult Read(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);

        if (bytes.Length == 0)
        {
            return NoteReadResult.Skipped("file is empty");
        }

        if (Array.IndexOf(bytes, (byte)0) >= 0)
        {
            return NoteReadResult.Skipped("file is binary (contains NUL bytes), not text");
        }

        string text;
        try
        {
            text = StrictUtf8.GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return NoteReadResult.Skipped("file is not valid UTF-8 text");
        }

        return string.IsNullOrWhiteSpace(text)
            ? NoteReadResult.Skipped("file is empty (only whitespace)")
            : NoteReadResult.Readable(text);
    }
}
