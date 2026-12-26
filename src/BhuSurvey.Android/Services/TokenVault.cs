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
            using var cipher=Cipher.GetInstance("AES/GCM/NoPadding")!; using var key=Key(); using var spec=new GCMParameterSpec(128,bytes[..12]); cipher.Init(CipherMode.DecryptMode,key,spec);
            return JsonSerializer.Deserialize<AuthTokens>(cipher.DoFinal(bytes[12..])!);
        } catch(Exception ex) when(ex is Java.Lang.Exception or JsonException or IOException) { Clear(); return null; }
    }
    public void Save(AuthTokens tokens)
    {
        using var cipher=Cipher.GetInstance("AES/GCM/NoPadding")!; using var key=Key(); cipher.Init(CipherMode.EncryptMode,key);
        var bytes=cipher.GetIV()!.Concat(cipher.DoFinal(JsonSerializer.SerializeToUtf8Bytes(tokens))!).ToArray(); string temp=PathName+".tmp"; File.WriteAllBytes(temp,bytes); File.Move(temp,PathName,true);
    }
    public void Clear() { if(File.Exists(PathName)) File.Delete(PathName); }
}
