package com.dravio.pending;

import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.system.ErrnoException;
import android.system.Os;
import android.system.OsConstants;
import android.system.StructStat;
import java.io.File;
import java.io.FileDescriptor;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.RandomAccessFile;
import java.nio.channels.FileLock;
import java.security.KeyStore;
import java.security.MessageDigest;
import java.util.Arrays;
import java.util.UUID;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/**
 * Android candidate: no exported key, no backup directory, no fixture config.
 * All callers share the same account lock (including other app processes).
 * Errors are propagated; there is no plaintext or temporary-key fallback.
 * Requires device/IL2CPP and crash-durability verification before approval.
 */
public final class DravioPendingVault {
    private static final Object PROCESS_LOCK = new Object();
    private static final int MAX_BLOB = 32 + 58 + 128 + 1000000;
    private static final String SLOT = "pending-command-v1";
    private static final byte[] MARKER = new byte[] {68, 80, 67, 49};
    private final String realm;
    private final File directory;

    public DravioPendingVault(Context context, String realm) throws Exception {
        if (context == null || realm == null || !realm.matches("[0-9a-f]{64}"))
            throw new IllegalArgumentException("Vault realm required");
        this.realm = realm;
        File parent = context.getNoBackupFilesDir();
        if (parent == null) throw new IOException("No-backup directory unavailable");
        synchronized (PROCESS_LOCK) {
            directory = childDirectory(childDirectory(parent, "dravio-pending-v1"), realm);
        }
    }

    private static StructStat stat(File file) throws Exception {
        try { return Os.lstat(file.getAbsolutePath()); }
        catch (ErrnoException e) {
            if (e.errno == OsConstants.ENOENT) return null;
            throw e;
        }
    }

    private static void syncDirectory(File dir) throws Exception {
        FileDescriptor fd = Os.open(dir.getAbsolutePath(), OsConstants.O_RDONLY | OsConstants.O_DIRECTORY, 0);
        try { Os.fsync(fd); } finally { Os.close(fd); }
    }

    private static File childDirectory(File parent, String name) throws Exception {
        StructStat base = stat(parent);
        if (base == null || !OsConstants.S_ISDIR(base.st_mode))
            throw new IOException("Unsafe vault parent");
        File child = new File(parent, name);
        StructStat value = stat(child);
        if (value == null) {
            if (!child.mkdir() && stat(child) == null) throw new IOException("Vault directory unavailable");
            syncDirectory(parent);
            value = stat(child);
        }
        if (value == null || !OsConstants.S_ISDIR(value.st_mode))
            throw new IOException("Unsafe vault directory");
        return child;
    }

    private static void uid(String uid) {
        if (uid == null || !UUID.fromString(uid).toString().equals(uid) ||
            uid.equals("00000000-0000-0000-0000-000000000000"))
            throw new IllegalArgumentException("Verified UID required");
    }

    private static void slot(String slot) {
        if (!SLOT.equals(slot)) throw new IllegalArgumentException("Invalid vault slot");
    }

    private File record(String uid) { return new File(directory, uid + ".dpc1"); }
    private File marker(String uid) { return new File(directory, uid + ".key-marker"); }
    private String alias(String uid) { return "dravio.pending.v1." + realm + "." + uid; }

    private interface Operation<T> { T run() throws Exception; }
    private <T> T locked(String uid, Operation<T> operation) throws Exception {
        uid(uid);
        synchronized (PROCESS_LOCK) {
            File lock = new File(directory, uid + ".lock");
            StructStat s = stat(lock);
            if (s != null && !OsConstants.S_ISREG(s.st_mode)) throw new IOException("Unsafe vault lock");
            try (RandomAccessFile file = new RandomAccessFile(lock, "rw");
                 FileLock lease = file.getChannel().lock()) {
                return operation.run();
            }
        }
    }

    private static byte[] readFile(File file, int max) throws Exception {
        StructStat s = stat(file);
        if (s == null) return null; // ENOENT only, never permission/corruption
        if (!OsConstants.S_ISREG(s.st_mode) || s.st_size < 1 || s.st_size > max)
            throw new IOException("Invalid vault record");
        byte[] value = new byte[(int)s.st_size];
        try (FileInputStream in = new FileInputStream(file)) {
            int offset = 0;
            while (offset < value.length) {
                int count = in.read(value, offset, value.length - offset);
                if (count <= 0) throw new IOException("Truncated vault record");
                offset += count;
            }
            if (in.read() != -1) throw new IOException("Vault record changed");
        }
        return value;
    }

    // Same-directory temporary write + atomic rename. Caller holds the
    // per-account process/file lock for the entire absence check and rename.
    // Private directory, all writers use that lock. No overwrite of a known
    // pending record; failed rename/fsync throws, no command is admitted.
    private boolean createFile(File target, byte[] value) throws Exception {
        if (stat(target) != null) return false;
        File tmp = File.createTempFile("pending-", ".tmp", directory);
        try {
            try (FileOutputStream out = new FileOutputStream(tmp)) {
                out.write(value);
                out.getFD().sync();
            }
            if (stat(target) != null) return false;
            Os.rename(tmp.getAbsolutePath(), target.getAbsolutePath());
            syncDirectory(directory);
            return true;
        } finally {
            // May leave only encrypted temp bytes after process death.
            // Never remove the published target on an ambiguous failure.
            if (tmp.exists()) tmp.delete();
        }
    }

    private KeyStore keys() throws Exception {
        KeyStore store = KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        return store;
    }

    private SecretKey existing(String uid) throws Exception {
        if (!Arrays.equals(readFile(marker(uid), MARKER.length), MARKER))
            throw new IOException("Vault enrollment unavailable");
        java.security.Key key = keys().getKey(alias(uid), null);
        if (!(key instanceof SecretKey) || !"AES".equals(key.getAlgorithm()))
            throw new IOException("Existing AES key unavailable");
        return (SecretKey)key;
    }

    /** Only the verified account enrollment path may call this method.
     * A marker is published first; a crash or lost key blocks instead of
     * silently replacing a key that may have protected a pending command. */
    public void provisionForVerifiedAccount(String uid) throws Exception {
        locked(uid, () -> {
            if (stat(marker(uid)) != null) { existing(uid); return null; }
            if (stat(record(uid)) != null || keys().containsAlias(alias(uid)))
                throw new IOException("Unresolved vault enrollment");
            if (!createFile(marker(uid), MARKER)) throw new IOException("Vault enrollment conflict");
            KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore");
            generator.init(new KeyGenParameterSpec.Builder(alias(uid),
                KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                .setKeySize(256)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .setRandomizedEncryptionRequired(true)
                .build());
            generator.generateKey(); // no getEncoded(), never export the key
            existing(uid);
            return null;
        });
    }

    public void requireExisting(String uid) throws Exception {
        locked(uid, () -> { existing(uid); return null; });
    }

    // Packet = provider-generated 96-bit nonce, ciphertext, 128-bit tag.
    public byte[] encrypt(String uid, byte[] plain, byte[] aad) throws Exception {
        try {
            return locked(uid, () -> {
                if (plain == null || plain.length < 1 || plain.length > MAX_BLOB || aad == null)
                    throw new IOException("Invalid plaintext bounds");
                Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
                cipher.init(Cipher.ENCRYPT_MODE, existing(uid));
                cipher.updateAAD(aad);
                byte[] nonce = cipher.getIV();
                byte[] sealed = cipher.doFinal(plain);
                if (nonce == null || nonce.length != 12 || sealed.length != plain.length + 16)
                    throw new IOException("Invalid GCM framing");
                byte[] packet = new byte[12 + sealed.length];
                System.arraycopy(nonce, 0, packet, 0, 12);
                System.arraycopy(sealed, 0, packet, 12, sealed.length);
                return packet;
            });
        } finally { if (plain != null) Arrays.fill(plain, (byte)0); }
    }

    public byte[] decrypt(String uid, byte[] nonce, byte[] ciphertext, byte[] tag, byte[] aad) throws Exception {
        return locked(uid, () -> {
            if (nonce == null || nonce.length != 12 || tag == null || tag.length != 16 ||
                ciphertext == null || ciphertext.length < 1 || ciphertext.length > MAX_BLOB || aad == null)
                throw new IOException("Invalid GCM framing");
            Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
            cipher.init(Cipher.DECRYPT_MODE, existing(uid), new GCMParameterSpec(128, nonce));
            cipher.updateAAD(aad);
            byte[] joined = new byte[ciphertext.length + tag.length];
            System.arraycopy(ciphertext, 0, joined, 0, ciphertext.length);
            System.arraycopy(tag, 0, joined, ciphertext.length, tag.length);
            return cipher.doFinal(joined); // authentication before plaintext crosses JNI
        });
    }

    // An empty returned array is solely the ENOENT sentinel; zero-byte
    // existing files are corruption, not absence.
    public byte[] read(String uid, String slot) throws Exception {
        slot(slot);
        return locked(uid, () -> {
            existing(uid);
            // A previous process may have died after rename/unlink but before
            // the directory fsync. Confirm the observed namespace durably
            // before returning an existing record OR true absence.
            byte[] value = readFile(record(uid), MAX_BLOB);
            syncDirectory(directory);
            return value == null ? new byte[0] : value;
        });
    }

    public boolean tryCreate(String uid, String slot, byte[] ciphertext) throws Exception {
        slot(slot);
        return locked(uid, () -> {
            existing(uid);
            if (ciphertext == null || ciphertext.length < 1 || ciphertext.length > MAX_BLOB)
                throw new IOException("Invalid sealed bounds");
            return createFile(record(uid), ciphertext);
        });
    }

    public boolean tryDelete(String uid, String slot, byte[] expected) throws Exception {
        slot(slot);
        return locked(uid, () -> {
            existing(uid);
            File file = record(uid);
            byte[] value = readFile(file, MAX_BLOB);
            if (value == null || expected == null || !MessageDigest.isEqual(value, expected)) return false;
            Os.unlink(file.getAbsolutePath());
            syncDirectory(directory);
            return true;
        });
    }
}
