package com.bigfatfish.pet;

import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.AtomicFile;

import java.io.File;
import java.io.FileNotFoundException;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.util.Arrays;

import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

// Only the personal API credential goes here. The encryption key never leaves AndroidKeyStore.
public final class FishKeyStore {
    private static final String ALIAS = "BigFatFish.DeepSeek.v1";
    private static final String STORE = "AndroidKeyStore";
    private static final int IV = 12;
    private static AtomicFile file(Context context) {
        return new AtomicFile(new File(context.getNoBackupFilesDir(), "deepseek.v1"));
    }
    private static SecretKey key(boolean create) throws Exception {
        KeyStore store = KeyStore.getInstance(STORE);
        store.load(null);
        SecretKey current = (SecretKey)store.getKey(ALIAS, null);
        if (current != null || !create) return current;
        KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, STORE);
        generator.init(new KeyGenParameterSpec.Builder(ALIAS,
                KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .setKeySize(256).build());
        return generator.generateKey();
    }

    public static synchronized String read(Context context) throws Exception {
        byte[] data;
        try { data = file(context).readFully(); }
        catch (FileNotFoundException missing) { return ""; }
        if (data.length <= IV + 16 || data.length > 1024) throw new IllegalStateException();
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.DECRYPT_MODE, key(false), new GCMParameterSpec(128, data, 0, IV));
        byte[] plain = cipher.doFinal(data, IV, data.length - IV);
        try { return new String(plain, StandardCharsets.UTF_8); }
        finally { Arrays.fill(plain, (byte)0); }
    }

    public static synchronized void write(Context context, String value) throws Exception {
        AtomicFile file = file(context);
        if (value.isEmpty()) {
            file.delete();
            KeyStore store = KeyStore.getInstance(STORE);
            store.load(null);
            if (store.containsAlias(ALIAS)) store.deleteEntry(ALIAS);
            if (file.getBaseFile().exists()) throw new IllegalStateException();
            return;
        }
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE, key(true));
        byte[] iv = cipher.getIV();
        if (iv.length != IV) throw new IllegalStateException();
        byte[] plain = value.getBytes(StandardCharsets.UTF_8);
        byte[] encrypted;
        try { encrypted = cipher.doFinal(plain); }
        finally { Arrays.fill(plain, (byte)0); }
        FileOutputStream stream = file.startWrite();
        try {
            stream.write(iv);
            stream.write(encrypted);
            file.finishWrite(stream);
        } catch (Exception e) {
            file.failWrite(stream);
            throw e;
        }
        if (!value.equals(read(context))) throw new IllegalStateException();
    }
}
