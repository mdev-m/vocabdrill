using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace VocabDrill;

internal static class ContentFile
{
    private const char ByteOrderMark = '﻿';

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    internal static bool TryReadBytes(
        string path,
        Func<string, byte[]> readAllBytes,
        out byte[] bytes,
        [NotNullWhen(false)] out Exception? failure)
    {
        try
        {
            bytes = readAllBytes(path);
            failure = null;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            bytes = [];
            failure = exception;
            return false;
        }
    }

    internal static string? Decode(byte[] bytes)
    {
        string text;
        try
        {
            text = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }

        return text.StartsWith(ByteOrderMark) ? text[1..] : text;
    }

    internal static ReadOnlyMemory<byte> WithoutBom(byte[] bytes) =>
        bytes.AsSpan().StartsWith(Utf8Bom) ? bytes.AsMemory(Utf8Bom.Length) : bytes;
}
