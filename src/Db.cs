using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

// The inbox only needs integers, text and NULL. Bind values instead of
// interpolating user or model input into a statement. Text is strict UTF-8.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
internal sealed class Db : IDisposable {
    const string Library = "winsqlite3.dll";
    const int Row = 100, Done = 101;
    static readonly IntPtr Transient = new IntPtr(-1);
    IntPtr handle;

    [DllImport(Library)] static extern int sqlite3_open_v2(byte[] path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport(Library)] static extern int sqlite3_close_v2(IntPtr db);
    [DllImport(Library)] static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
    [DllImport(Library)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int size, out IntPtr stmt, IntPtr tail);
    [DllImport(Library)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Library)] static extern int sqlite3_bind_parameter_count(IntPtr stmt);
    [DllImport(Library)] static extern int sqlite3_bind_null(IntPtr stmt, int index);
    [DllImport(Library)] static extern int sqlite3_bind_int64(IntPtr stmt, int index, long value);
    [DllImport(Library)] static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] text, int size, IntPtr destroy);
    [DllImport(Library)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Library)] static extern int sqlite3_changes(IntPtr db);
    [DllImport(Library)] static extern int sqlite3_column_count(IntPtr stmt);
    [DllImport(Library)] static extern int sqlite3_column_type(IntPtr stmt, int index);
    [DllImport(Library)] static extern long sqlite3_column_int64(IntPtr stmt, int index);
    [DllImport(Library)] static extern IntPtr sqlite3_column_text(IntPtr stmt, int index);
    [DllImport(Library)] static extern int sqlite3_column_bytes(IntPtr stmt, int index);

    static byte[] Z(string value) { return Store.Utf8.GetBytes(value + "\0"); }
    static void Check(int rc) {
        // Never expose SQL or user data in diagnostics.
        if (rc != 0) throw new IOException("BBQ storage error " + rc);
    }

    public Db(string path) {
        try {
            Check(sqlite3_open_v2(Z(path), out handle, 2 | 4, IntPtr.Zero)); // READWRITE | CREATE
            Check(sqlite3_busy_timeout(handle, 2500));
        } catch {
            Dispose();
            throw;
        }
    }

    public void Dispose() {
        if (handle != IntPtr.Zero) sqlite3_close_v2(handle);
        handle = IntPtr.Zero;
    }

    IntPtr Prepare(string sql, object[] args) {
        if (handle == IntPtr.Zero) throw new ObjectDisposedException("Db");
        IntPtr stmt;
        Check(sqlite3_prepare_v2(handle, Z(sql), -1, out stmt, IntPtr.Zero));
        if (stmt == IntPtr.Zero) throw new InvalidOperationException("Empty statement.");
        try {
            if (args == null) args = new object[] { null };
            if (sqlite3_bind_parameter_count(stmt) != args.Length)
                throw new InvalidOperationException("Missing database argument.");
            for (int i = 0; i < args.Length; i++) {
                object value = args[i];
                if (value == null) Check(sqlite3_bind_null(stmt, i + 1));
                else if (value is string) {
                    var bytes = Z((string)value);
                    Check(sqlite3_bind_text(stmt, i + 1, bytes, bytes.Length - 1, Transient));
                } else if (value is long || value is int || value is bool)
                    Check(sqlite3_bind_int64(stmt, i + 1, Convert.ToInt64(value)));
                else throw new ArgumentException("Unsupported database value type.");
            }
            return stmt;
        } catch {
            sqlite3_finalize(stmt);
            throw;
        }
    }

    public int Exec(string sql, params object[] args) {
        IntPtr stmt = Prepare(sql, args);
        try {
            int rc = sqlite3_step(stmt);
            if (rc != Done) Check(rc);
            return sqlite3_changes(handle);
        } finally { sqlite3_finalize(stmt); }
    }

    static object Field(IntPtr stmt, int index) {
        switch (sqlite3_column_type(stmt, index)) {
            case 1: return sqlite3_column_int64(stmt, index);
            case 3:
                IntPtr ptr = sqlite3_column_text(stmt, index);
                if (ptr == IntPtr.Zero) throw new IOException("Cannot read database text.");
                var bytes = new byte[sqlite3_column_bytes(stmt, index)];
                Marshal.Copy(ptr, bytes, 0, bytes.Length);
                return Store.Utf8.GetString(bytes);
            case 5: return null;
            default: throw new InvalidDataException("Unexpected database value type.");
        }
    }

    public List<object[]> Rows(string sql, params object[] args) {
        IntPtr stmt = Prepare(sql, args);
        try {
            var rows = new List<object[]>();
            int rc;
            while ((rc = sqlite3_step(stmt)) == Row) {
                var row = new object[sqlite3_column_count(stmt)];
                for (int i = 0; i < row.Length; i++) row[i] = Field(stmt, i);
                rows.Add(row);
            }
            if (rc != Done) Check(rc);
            return rows;
        } finally { sqlite3_finalize(stmt); }
    }
}
