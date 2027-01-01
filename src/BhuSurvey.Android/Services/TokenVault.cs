using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Android.Content;
using Android.Security.Keystore;
using BhuSurvey.Contracts;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using CipherMode=Javax.Crypto.CipherMode;

namespace BhuSurvey.Android.Services;

/// <summary>Only encrypted bearer tokens are persisted. The non-exportable AES key lives in Android Keystore.</summary>
public sealed class TokenVault(Context context,string endpoint)
{
    private const string Alias="bhusurvey.account.tokens.v1";
    private string PathName=>Path.Combine(context.FilesDir!.AbsolutePath,"account-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(endpoint)))+".sealed");
    private static IKey Key()
    {
        using var store=KeyStore.GetInstance("AndroidKeyStore")!; store.Load(null);
        if(!store.ContainsAlias(Alias)) {
            using var generator=KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes,"AndroidKeyStore")!;
            using var spec=new KeyGenParameterSpec.Builder(Alias,KeyStorePurpose.Encrypt|KeyStorePurpose.Decrypt).SetBlockModes(KeyProperties.BlockModeGcm)!.SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)!.Build(); generator.Init(spec); generator.GenerateKey();
        }
        return store.GetKey(Alias,null)!;
    }
    public AuthTokens? Read()
    {
        try {
            if(!File.Exists(PathName)) return null; byte[] bytes=File.ReadAllBytes(PathName); if(bytes.Length<29) return null;
            return JsonSerializer.Deserialize<AuthTokens>(Unseal(bytes));
        } catch(Exception ex) when(ex is Java.Lang.Exception or JsonException or IOException) { Clear(); return null; }
    }
    public void Save(AuthTokens tokens)
    {
        var bytes=Seal(JsonSerializer.SerializeToUtf8Bytes(tokens)); string temp=PathName+".tmp"; File.WriteAllBytes(temp,bytes); File.Move(temp,PathName,true);
    }
    internal static byte[] Seal(byte[] data)
    {
        using var cipher=Cipher.GetInstance("AES/GCM/NoPadding")!;using var key=Key();cipher.Init(CipherMode.EncryptMode,key);
        return cipher.GetIV()!.Concat(cipher.DoFinal(data)!).ToArray();
    }
    internal static byte[] Unseal(byte[] data)
    {
        if(data.Length<29)throw new IOException("Protected account data is incomplete.");
        using var cipher=Cipher.GetInstance("AES/GCM/NoPadding")!;using var key=Key();using var spec=new GCMParameterSpec(128,data[..12]);cipher.Init(CipherMode.DecryptMode,key,spec);return cipher.DoFinal(data[12..])!;
    }
    public void Clear() { if(File.Exists(PathName)) File.Delete(PathName); }
}
