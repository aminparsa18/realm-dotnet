////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

using System;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Threading;

namespace Realms;

/// <summary>
/// A 12-byte unique identifier, laid out like a BSON ObjectId: a 4-byte big-endian timestamp (seconds since
/// the Unix epoch), a 5-byte per-process random value and a 3-byte big-endian counter.
/// </summary>
/// <remarks>
/// Values are ordered by their bytes, so identifiers generated later sort after earlier ones (at a resolution
/// of one second). The string form is 24 lowercase hexadecimal characters.
/// </remarks>
public readonly struct ObjectId : IComparable<ObjectId>, IComparable, IEquatable<ObjectId>
{
    private const int ByteLength = 12;

    private static readonly long _processRandom = (uint)RandomNumberGenerator.GetInt32(int.MaxValue) | ((long)RandomNumberGenerator.GetInt32(256) << 32);

    private static int _counter = RandomNumberGenerator.GetInt32(0x00ffffff);

    private readonly int _a;
    private readonly int _b;
    private readonly int _c;

    /// <summary>
    /// Gets an <see cref="ObjectId"/> with all bytes set to zero.
    /// </summary>
    /// <value>The empty <see cref="ObjectId"/>.</value>
    public static ObjectId Empty => default;

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectId"/> struct from its 12 bytes.
    /// </summary>
    /// <param name="bytes">The 12 bytes of the identifier.</param>
    /// <exception cref="ArgumentException">Thrown if <paramref name="bytes"/> is not exactly 12 bytes long.</exception>
    public ObjectId(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != ByteLength)
        {
            throw new ArgumentException($"An ObjectId must be {ByteLength} bytes long, but got {bytes.Length}.", nameof(bytes));
        }

        _a = BinaryPrimitives.ReadInt32BigEndian(bytes);
        _b = BinaryPrimitives.ReadInt32BigEndian(bytes[4..]);
        _c = BinaryPrimitives.ReadInt32BigEndian(bytes[8..]);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectId"/> struct from its 12 bytes.
    /// </summary>
    /// <param name="bytes">The 12 bytes of the identifier.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="bytes"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Thrown if <paramref name="bytes"/> is not exactly 12 bytes long.</exception>
    public ObjectId(byte[] bytes)
        : this(new ReadOnlySpan<byte>(bytes ?? throw new ArgumentNullException(nameof(bytes))))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectId"/> struct from its 24-character hexadecimal string form.
    /// </summary>
    /// <param name="value">The hexadecimal representation of the identifier.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">Thrown if <paramref name="value"/> is not a valid ObjectId string.</exception>
    public ObjectId(string value)
    {
        this = Parse(value);
    }

    private ObjectId(int a, int b, int c)
    {
        _a = a;
        _b = b;
        _c = c;
    }

    /// <summary>
    /// Gets the timestamp part of the identifier, in seconds since the Unix epoch.
    /// </summary>
    /// <value>The timestamp the identifier was generated with.</value>
    public int Timestamp => _a;

    /// <summary>
    /// Gets the creation time encoded in the identifier, in UTC and with a resolution of one second.
    /// </summary>
    /// <value>The time the identifier was generated.</value>
    public DateTime CreationTime => DateTime.UnixEpoch.AddSeconds((uint)_a);

    /// <summary>
    /// Generates a new unique <see cref="ObjectId"/> using the current time.
    /// </summary>
    /// <returns>A new <see cref="ObjectId"/>.</returns>
    public static ObjectId GenerateNewId() => GenerateNewId(DateTime.UtcNow);

    /// <summary>
    /// Generates a new unique <see cref="ObjectId"/> using the supplied time as its timestamp.
    /// </summary>
    /// <param name="timestamp">The time to encode. It is converted to UTC and truncated to whole seconds.</param>
    /// <returns>A new <see cref="ObjectId"/>.</returns>
    public static ObjectId GenerateNewId(DateTime timestamp)
    {
        var seconds = (long)Math.Floor((timestamp.ToUniversalTime() - DateTime.UnixEpoch).TotalSeconds);
        if (seconds is < 0 or > uint.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(timestamp), "The timestamp must be representable as an unsigned 32-bit number of seconds since the Unix epoch.");
        }

        return GenerateNewId((int)(uint)seconds);
    }

    /// <summary>
    /// Generates a new unique <see cref="ObjectId"/> using the supplied number of seconds since the Unix epoch as its timestamp.
    /// </summary>
    /// <param name="timestamp">The timestamp to encode, in seconds since the Unix epoch.</param>
    /// <returns>A new <see cref="ObjectId"/>.</returns>
    public static ObjectId GenerateNewId(int timestamp)
    {
        var counter = Interlocked.Increment(ref _counter) & 0x00ffffff;
        return new ObjectId(timestamp, (int)(_processRandom >> 8), (int)(_processRandom << 24) | counter);
    }

    /// <summary>
    /// Parses a 24-character hexadecimal string into an <see cref="ObjectId"/>.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <returns>The parsed <see cref="ObjectId"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="FormatException">Thrown if <paramref name="value"/> is not a valid ObjectId string.</exception>
    public static ObjectId Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!TryParse(value, out var result))
        {
            throw new FormatException($"'{value}' is not a valid 24 digit hex string.");
        }

        return result;
    }

    /// <summary>
    /// Tries to parse a 24-character hexadecimal string into an <see cref="ObjectId"/>.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="result">The parsed <see cref="ObjectId"/>, or <see cref="Empty"/> if parsing failed.</param>
    /// <returns><c>true</c> if <paramref name="value"/> was parsed successfully; otherwise <c>false</c>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? value, out ObjectId result)
    {
        result = default;
        if (value is null || value.Length != ByteLength * 2)
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[ByteLength];
        if (Convert.FromHexString(value, bytes, out _, out var written) != System.Buffers.OperationStatus.Done || written != ByteLength)
        {
            return false;
        }

        result = new ObjectId(bytes);
        return true;
    }

    /// <summary>
    /// Returns the 12 bytes of the identifier.
    /// </summary>
    /// <returns>A new array containing the bytes of the identifier.</returns>
    public byte[] ToByteArray()
    {
        var bytes = new byte[ByteLength];
        WriteBytes(bytes);
        return bytes;
    }

    /// <summary>
    /// Returns the 24-character lowercase hexadecimal representation of the identifier.
    /// </summary>
    /// <returns>The hexadecimal string.</returns>
    public override string ToString()
    {
        Span<byte> bytes = stackalloc byte[ByteLength];
        WriteBytes(bytes);
        return Convert.ToHexStringLower(bytes);
    }

    /// <inheritdoc/>
    public int CompareTo(ObjectId other)
    {
        var result = ((uint)_a).CompareTo((uint)other._a);
        if (result != 0)
        {
            return result;
        }

        result = ((uint)_b).CompareTo((uint)other._b);
        return result != 0 ? result : ((uint)_c).CompareTo((uint)other._c);
    }

    /// <inheritdoc/>
    public int CompareTo(object? obj) => obj switch
    {
        null => 1,
        ObjectId other => CompareTo(other),
        _ => throw new ArgumentException($"Object must be of type {nameof(ObjectId)}.", nameof(obj)),
    };

    /// <inheritdoc/>
    public bool Equals(ObjectId other) => _a == other._a && _b == other._b && _c == other._c;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ObjectId other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_a, _b, _c);

    /// <summary>
    /// Compares two <see cref="ObjectId"/> values for equality.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if the values are equal; otherwise <c>false</c>.</returns>
    public static bool operator ==(ObjectId left, ObjectId right) => left.Equals(right);

    /// <summary>
    /// Compares two <see cref="ObjectId"/> values for inequality.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if the values differ; otherwise <c>false</c>.</returns>
    public static bool operator !=(ObjectId left, ObjectId right) => !left.Equals(right);

    /// <summary>
    /// Determines whether one <see cref="ObjectId"/> sorts before another.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if <paramref name="left"/> is less than <paramref name="right"/>; otherwise <c>false</c>.</returns>
    public static bool operator <(ObjectId left, ObjectId right) => left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether one <see cref="ObjectId"/> sorts before or equal to another.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if <paramref name="left"/> is less than or equal to <paramref name="right"/>; otherwise <c>false</c>.</returns>
    public static bool operator <=(ObjectId left, ObjectId right) => left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether one <see cref="ObjectId"/> sorts after another.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if <paramref name="left"/> is greater than <paramref name="right"/>; otherwise <c>false</c>.</returns>
    public static bool operator >(ObjectId left, ObjectId right) => left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether one <see cref="ObjectId"/> sorts after or equal to another.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><c>true</c> if <paramref name="left"/> is greater than or equal to <paramref name="right"/>; otherwise <c>false</c>.</returns>
    public static bool operator >=(ObjectId left, ObjectId right) => left.CompareTo(right) >= 0;

    internal void WriteBytes(Span<byte> destination)
    {
        BinaryPrimitives.WriteInt32BigEndian(destination, _a);
        BinaryPrimitives.WriteInt32BigEndian(destination[4..], _b);
        BinaryPrimitives.WriteInt32BigEndian(destination[8..], _c);
    }
}
