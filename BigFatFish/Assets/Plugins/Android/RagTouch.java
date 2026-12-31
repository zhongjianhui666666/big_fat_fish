package com.bigfatfish.pet;

import android.app.Activity;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.view.View;
import android.view.Window;
import java.lang.reflect.InvocationTargetException;
import java.lang.reflect.Proxy;
import java.util.Arrays;

// Observe edges only during manual play. Always forward the original call to Unity.
public final class RagTouch {
    private final int[] buffer = new int[128 * 5];
    private int size;
    private volatile boolean closed, failed;
    private Window.Callback original, observer;
    private final Window window;
    private final Activity owner;

    public RagTouch(Activity activity) {
        owner = activity;
        window = activity.getWindow();
        activity.runOnUiThread(() -> {
            if (closed) return;
            try {
                original = window.getCallback();
                View decor = window.getDecorView();
                observer = (Window.Callback) Proxy.newProxyInstance(
                    RagTouch.class.getClassLoader(), new Class<?>[]{Window.Callback.class},
                    (proxy, method, args) -> {
                        if (!closed && method.getName().equals("dispatchTouchEvent"))
                            record((MotionEvent) args[0], decor);
                        try { return method.invoke(original, args); }
                        catch (InvocationTargetException e) { throw e.getCause(); }
                    });
                window.setCallback(observer);
            } catch (RuntimeException e) { failed = true; }
        });
    }

    private synchronized void record(MotionEvent event, View view) {
        int action = event.getActionMasked();
        if (action == MotionEvent.ACTION_MOVE) return;
        boolean down = action == MotionEvent.ACTION_DOWN || action == MotionEvent.ACTION_POINTER_DOWN;
        boolean cancel = action == MotionEvent.ACTION_CANCEL;
        if (!down && !cancel && action != MotionEvent.ACTION_UP && action != MotionEvent.ACTION_POINTER_UP) return;
        int i = event.getActionIndex();
        if (size == buffer.length) { size = 0; cancel = true; }
        buffer[size++] = (int)event.getEventTime();
        buffer[size++] = cancel ? -1 : event.getPointerId(i);
        buffer[size++] = down ? 1 : 0;
        buffer[size++] = (int)(event.getX(i) * 100000 / Math.max(1, view.getWidth()));
        buffer[size++] = (int)(event.getY(i) * 100000 / Math.max(1, view.getHeight()));
    }

    // Report ages on the same uptime clock as MotionEvent, even after device sleep.
    public synchronized int[] drain() {
        if (failed) return new int[0];
        if (size == 0) return null;
        int now = (int)SystemClock.uptimeMillis();
        int[] result = Arrays.copyOf(buffer, size);
        for (int i = 0; i < size; i += 5) result[i] = now - result[i];
        size = 0;
        return result;
    }

    public void close() {
        closed = true;
        owner.runOnUiThread(() -> {
            if (observer != null && window.getCallback() == observer) window.setCallback(original);
        });
    }
}
