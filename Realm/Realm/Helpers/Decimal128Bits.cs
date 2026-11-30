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

namespace Realms.Helpers;

/// <summary>
/// Converts between <see cref="decimal"/> and the IEEE 754-2008 decimal128 (binary integer decimal) encoding
/// that Realm Core uses to store decimal values.
/// </summary>
internal static class Decimal128Bits
{
    private const int ExponentBias = 6176;
    private const int MaxDecimalScale = 28;

    // The largest number of digits a decimal128 coefficient can have. Dropping more digits than this always yields zero.
    private const int MaxCoefficientDigits = 34;

    private const ulong SignMask = 1UL << 63;
    private const ulong CoefficientHighMask = (1UL << 49) - 1;

    private static readonly UInt128 DecimalCoefficientLimit = UInt128.One << 96;

    private static readonly UInt128[] PowersOfTen = CreatePowersOfTen();

    public static (ulong High, ulong Low) FromDecimal(decimal value)
    {
        Span<int> parts = stackalloc int[4];
        decimal.GetBits(value, parts);

        var coefficient = ((UInt128)(uint)parts[2] << 64) | ((UInt128)(uint)parts[1] << 32) | (uint)parts[0];
        var scale = (parts[3] >> 16) & 0xFF;
        var isNegative = parts[3] < 0;

        var high = (ulong)(ExponentBias - scale) << 49;
        high |= (ulong)(coefficient >> 64);
        if (isNegative)
        {
            high |= SignMask;
        }

        return (high, (ulong)coefficient);
    }

    public static decimal ToDecimal(ulong high, ulong low)
    {
        var isNegative = (high & SignMask) != 0;

        if (((high >> 61) & 0b11) == 0b11)
        {
            if (((high >> 59) & 0b11) == 0b11)
            {
                var kind = ((high >> 58) & 1) == 0 ? "infinity" : "NaN";
                throw new OverflowException($"The stored decimal value is {kind}, which cannot be represented as System.Decimal.");
            }

            // The large-coefficient form always encodes a coefficient above 10^34 - 1, which is non-canonical and reads as zero.
            return 0m;
        }

        var exponent = (int)((high >> 49) & 0x3FFF) - ExponentBias;
        var coefficient = ((UInt128)(high & CoefficientHighMask) << 64) | low;

        if (coefficient == UInt128.Zero)
        {
            // Keep the scale of zeros such as 0.00, so that a decimal round-trips unchanged.
            return Create(UInt128.Zero, Math.Clamp(-exponent, 0, MaxDecimalScale), isNegative);
        }

        if (exponent >= 0)
        {
            return FromPositiveExponent(coefficient, exponent, isNegative);
        }

        return FromNegativeExponent(coefficient, -exponent, isNegative);
    }

    private static decimal FromPositiveExponent(UInt128 coefficient, int exponent, bool isNegative)
    {
        for (var i = 0; i < exponent && coefficient < DecimalCoefficientLimit; i++)
        {
            coefficient *= 10;
        }

        if (coefficient >= DecimalCoefficientLimit)
        {
            throw new OverflowException("The stored decimal value is too large for System.Decimal.");
        }

        return Create(coefficient, 0, isNegative);
    }

    private static decimal FromNegativeExponent(UInt128 coefficient, int scale, bool isNegative)
    {
        // Drop the fewest trailing digits that bring both the scale and the coefficient within decimal's range,
        // rounding half to even like decimal arithmetic does.
        var dropped = Math.Max(0, scale - MaxDecimalScale);
        while (true)
        {
            if (dropped > MaxCoefficientDigits)
            {
                return 0m;
            }

            var divisor = PowersOfTen[dropped];
            var quotient = coefficient / divisor;
            if (quotient >= DecimalCoefficientLimit)
            {
                dropped++;
                continue;
            }

            if (dropped > 0)
            {
                var remainder = coefficient % divisor;
                var half = divisor / 2;
                if (remainder > half || (remainder == half && (quotient & UInt128.One) == UInt128.One))
                {
                    quotient++;
                }

                if (quotient >= DecimalCoefficientLimit)
                {
                    dropped++;
                    continue;
                }
            }

            if (dropped > scale)
            {
                throw new OverflowException("The stored decimal value is too large for System.Decimal.");
            }

            return Create(quotient, scale - dropped, isNegative);
        }
    }

    private static decimal Create(UInt128 coefficient, int scale, bool isNegative)
        => new((int)(uint)coefficient, (int)(uint)(coefficient >> 32), (int)(uint)(coefficient >> 64), isNegative, (byte)scale);

    private static UInt128[] CreatePowersOfTen()
    {
        var result = new UInt128[MaxCoefficientDigits + 1];
        result[0] = UInt128.One;
        for (var i = 1; i < result.Length; i++)
        {
            result[i] = result[i - 1] * 10;
        }

        return result;
    }
}
