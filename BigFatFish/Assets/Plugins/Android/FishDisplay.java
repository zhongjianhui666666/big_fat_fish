package com.bigfatfish.pet;

import android.app.Activity;
import android.view.Display;
import android.view.WindowManager;

public final class FishDisplay {
    public static int request(Activity activity) {
        Display display = activity.getWindowManager().getDefaultDisplay();
        Display.Mode current = display.getMode();
        float best = current.getRefreshRate();
        for (Display.Mode mode : display.getSupportedModes()) {
            if (mode.getPhysicalWidth() == current.getPhysicalWidth()
                    && mode.getPhysicalHeight() == current.getPhysicalHeight())
                best = Math.max(best, mode.getRefreshRate());
        }
        final float rate = best;
        activity.runOnUiThread(() -> {
            if (activity.isDestroyed() || activity.isFinishing()) return;
            WindowManager.LayoutParams params = activity.getWindow().getAttributes();
            params.preferredRefreshRate = rate;
            activity.getWindow().setAttributes(params);
        });
        return Math.round(rate);
    }
}
