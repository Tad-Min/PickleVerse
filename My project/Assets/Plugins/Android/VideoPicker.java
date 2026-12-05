package com.pickleverse.social;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;

// A headless Fragment receives the picker result with either Unity Android entry point.
@SuppressWarnings("deprecation")
public final class VideoPicker extends android.app.Fragment {
    private static final String TAG = "PickleVerseVideoPicker";
    private static final int PICK_VIDEO = 1;
    private static final String PICK_ERROR = "Không mở được hộp chọn tệp video.";
    private static final String READ_ERROR = "Không đọc được tệp video đã chọn.";
    private static final String SIZE_ERROR = "Video vượt quá 250 MB.";
    private Selection selection;

    public static Selection pick(Activity activity, String path, int maxBytes) {
        Selection result = new Selection(path, maxBytes);
        activity.runOnUiThread(() -> {
            try {
                if (result.released) return;
                if (activity.isFinishing() || activity.isDestroyed()
                        || activity.getFragmentManager().findFragmentByTag(TAG) != null) {
                    result.complete(null, PICK_ERROR);
                    return;
                }
                VideoPicker picker = new VideoPicker();
                picker.selection = result;
                activity.getFragmentManager().beginTransaction().add(picker, TAG).commitNow();
            } catch (RuntimeException error) {
                result.complete(null, PICK_ERROR);
            }
        });
        return result;
    }

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        setRetainInstance(true);
        if (selection == null || selection.released) {
            close();
            return;
        }
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT)
                .addCategory(Intent.CATEGORY_OPENABLE)
                .setType("video/mp4");
        try {
            startActivityForResult(intent, PICK_VIDEO);
        } catch (RuntimeException error) {
            selection.complete(null, PICK_ERROR);
            selection = null;
            close();
        }
    }

    @Override public void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != PICK_VIDEO) return;

        Selection result = selection;
        selection = null;
        close();
        if (result == null || result.released) return;
        if (resultCode != Activity.RESULT_OK) {
            result.complete(null, null);
            return;
        }
        Uri uri = data == null ? null : data.getData();
        if (uri == null) {
            result.complete(null, READ_ERROR);
            return;
        }
        ContentResolver resolver = getActivity().getApplicationContext().getContentResolver();
        new Thread(() -> result.copy(resolver, uri), "PickleVerseVideoCopy").start();
    }

    @Override public void onDestroy() {
        if (selection != null) selection.complete(null, null);
        super.onDestroy();
    }

    private void close() {
        getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }

    public static final class Selection {
        private final File file;
        private final int maxBytes;
        private volatile boolean released;
        private volatile boolean done;
        private String displayName;
        private String error;

        private Selection(String path, int maxBytes) {
            file = new File(path);
            this.maxBytes = maxBytes;
        }

        public boolean isDone() { return done; }
        public String getDisplayName() { return displayName; }
        public String getError() { return error; }

        // Unity releases after the upload, or earlier if the post editor closes.
        public synchronized void release() {
            released = true;
            if (done) file.delete();
        }

        private synchronized void complete(String name, String failure) {
            if (released || name == null) file.delete();
            displayName = name;
            error = failure;
            done = true;
        }

        private void copy(ContentResolver resolver, Uri uri) {
            String name = null;
            String failure = null;
            try {
                if (released) return;
                String pickedName = "video.mp4";
                String[] columns = { OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE };
                try (Cursor cursor = resolver.query(uri, columns, null, null, null)) {
                    if (cursor != null && cursor.moveToFirst()) {
                        int sizeIndex = cursor.getColumnIndex(OpenableColumns.SIZE);
                        if (sizeIndex >= 0 && !cursor.isNull(sizeIndex) && cursor.getLong(sizeIndex) > maxBytes) {
                            failure = SIZE_ERROR;
                            return;
                        }
                        int nameIndex = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                        if (nameIndex >= 0 && !cursor.isNull(nameIndex)) pickedName = cursor.getString(nameIndex);
                    }
                } catch (UnsupportedOperationException | IllegalArgumentException ignored) {
                    // Some providers offer an input stream without document metadata.
                }

                long total = 0;
                try (InputStream source = resolver.openInputStream(uri)) {
                    if (source == null) throw new IOException(READ_ERROR);
                    try (OutputStream target = new FileOutputStream(file)) {
                        byte[] buffer = new byte[64 * 1024];
                        int count;
                        while (!released && (count = source.read(buffer)) != -1) {
                            total += count;
                            if (total > maxBytes) {
                                failure = SIZE_ERROR;
                                return;
                            }
                            target.write(buffer, 0, count);
                        }
                    }
                }
                if (released) return;
                if (total == 0) throw new IOException(READ_ERROR);
                name = pickedName == null || pickedName.isEmpty() ? "video.mp4" : pickedName;
            } catch (IOException | RuntimeException error) {
                failure = READ_ERROR;
            } finally {
                complete(name, failure);
            }
        }
    }
}
