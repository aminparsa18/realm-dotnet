# Encrypt a Realm - .NET SDK
## Overview
You can encrypt your realms to ensure that the data stored to disk can't be
read outside of your application. You encrypt the realm file on
disk with AES-256 + SHA-2 by supplying a 64-byte encryption key when
opening the realm.

Realm transparently encrypts and decrypts data with standard
[AES-256 encryption](https://en.wikipedia.org/wiki/Advanced_Encryption_Standard) using the
first 256 bits of the given 512-bit encryption key. Realm
uses the other 256 bits of the 512-bit encryption key to validate
integrity using a [hash-based message authentication code
(HMAC)](https://en.wikipedia.org/wiki/HMAC).

> **WARNING:**
> Do not use cryptographically-weak hashes for realm encryption keys.
For optimal security, we recommend generating random rather than derived
encryption keys.
>

## Open an Encrypted Realm
Set `EncryptionKey` on the `RealmConfiguration` to a 64-byte key. A key of any
other length throws a `FormatException`. The following example generates a
random key on first launch, stores it with
[MAUI Secure Storage](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/storage/secure-storage),
and uses it to open the realm:

```csharp
const string KeyName = "realm-encryption-key";

var storedKey = await SecureStorage.Default.GetAsync(KeyName);
byte[] key;
if (storedKey is null)
{
    key = RandomNumberGenerator.GetBytes(64);
    await SecureStorage.Default.SetAsync(KeyName, Convert.ToBase64String(key));
}
else
{
    key = Convert.FromBase64String(storedKey);
}

var config = new RealmConfiguration("encrypted.realm")
{
    EncryptionKey = key,
};

var realm = await Realm.GetInstanceAsync(config);

```

> **NOTE:**
> You must encrypt a realm the first time you open it.
If you try to open an existing unencrypted realm using a configuration
that contains an encryption key, Realm throws a `RealmInvalidDatabaseException`. To encrypt an
existing realm, open it without a key and use `WriteCopy()` with a
configuration that has an `EncryptionKey`; the copy is written encrypted.
>

## Considerations
The following are key impacts to consider when encrypting a realm.

### Storing & Reusing Keys
You **must** pass the same encryption key every time you open the encrypted realm.
If you don't provide a key, or specify the wrong key, for an encrypted realm,
`GetInstance` throws a `RealmInvalidDatabaseException`. The same exception is
thrown when you open an unencrypted realm with a key.

Apps should store the encryption key securely, typically in the target
platform's secure key/value storage (the Android Keystore or the iOS Keychain),
so that other apps cannot read the key. MAUI Secure Storage wraps both.
Ultimately, it is the developer's responsibility to ensure that attackers
cannot access the key.

If the key is lost (for example, Secure Storage is cleared when the app is
reinstalled or restored to a new device), the data in the realm cannot be
recovered. Plan for this, for example by deleting the realm with
`Realm.DeleteRealm()` and starting fresh, or by re-creating the data from
another source.

### Performance Impact
Reads and writes on encrypted realms can be up to 10% slower than unencrypted realms.
