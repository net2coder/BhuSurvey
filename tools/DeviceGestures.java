import android.os.SystemClock;
import android.os.Looper;
import android.view.InputDevice;
import android.view.MotionEvent;
import android.view.InputEvent;

/** Shell-only emulator test helper. It is not part of the application APK. */
public final class DeviceGestures {

    private static void send(long start, int action, float[] xs, float[] ys) {
        MotionEvent.PointerProperties[] props = new MotionEvent.PointerProperties[xs.length];
        MotionEvent.PointerCoords[] coords = new MotionEvent.PointerCoords[xs.length];
        for (int i = 0; i < xs.length; i++) {
            props[i] = new MotionEvent.PointerProperties();
            props[i].id = i;
            props[i].toolType = MotionEvent.TOOL_TYPE_FINGER;
            coords[i] = new MotionEvent.PointerCoords();
            coords[i].x = xs[i];
            coords[i].y = ys[i];
            coords[i].pressure = 1;
            coords[i].size = 1;
        }
        MotionEvent event = MotionEvent.obtain(start, SystemClock.uptimeMillis(), action,
                xs.length, props, coords, 0, 0, 1, 1, 0, 0,
                InputDevice.SOURCE_TOUCHSCREEN, 0);
        try {
            Class<?> manager = Class.forName("android.hardware.input.InputManagerGlobal");
            Object instance = manager.getMethod("getInstance").invoke(null);
            boolean accepted = (Boolean) manager.getMethod("injectInputEvent", InputEvent.class, int.class)
                    .invoke(instance, event, 2);
            if (!accepted) throw new IllegalStateException("Touch injection rejected");
        } catch (ReflectiveOperationException error) {
            throw new IllegalStateException(error);
        }
        event.recycle();
    }

    public static void main(String[] args) throws InterruptedException {
        Looper.prepareMainLooper();
        Thread thread = new Thread(() -> gesture(args), "gesture-input");
        thread.start();
        thread.join();
    }

    private static void gesture(String[] args) {
        if (args.length != 5 || !(args[0].equals("pinch") || args[0].equals("doubletap"))) {
            throw new IllegalArgumentException("pinch|doubletap centerX centerY startSpan endSpan");
        }
        float x = Float.parseFloat(args[1]), y = Float.parseFloat(args[2]);
        float from = Float.parseFloat(args[3]), to = Float.parseFloat(args[4]);
        if (args[0].equals("doubletap")) {
            for (int tap = 0; tap < 2; tap++) {
                long start = SystemClock.uptimeMillis();
                send(start, MotionEvent.ACTION_DOWN, new float[]{x}, new float[]{y});
                SystemClock.sleep(30);
                send(start, MotionEvent.ACTION_UP, new float[]{x}, new float[]{y});
                SystemClock.sleep(60);
            }
        } else {
            long start = SystemClock.uptimeMillis();
            send(start, MotionEvent.ACTION_DOWN, new float[]{x - from / 2}, new float[]{y});
            send(start, MotionEvent.ACTION_POINTER_DOWN | (1 << MotionEvent.ACTION_POINTER_INDEX_SHIFT),
                    new float[]{x - from / 2, x + from / 2}, new float[]{y, y});
            for (int step = 0; step <= 36; step++) {
                float span = from + (to - from) * step / 36;
                send(start, MotionEvent.ACTION_MOVE, new float[]{x - span / 2, x + span / 2}, new float[]{y, y});
                SystemClock.sleep(16);
            }
            send(start, MotionEvent.ACTION_POINTER_UP | (1 << MotionEvent.ACTION_POINTER_INDEX_SHIFT),
                    new float[]{x - to / 2, x + to / 2}, new float[]{y, y});
            send(start, MotionEvent.ACTION_UP, new float[]{x - to / 2}, new float[]{y});
        }
        System.out.println("Injected " + args[0]);
    }
}
