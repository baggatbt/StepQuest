package com.stepquest.steps;

import android.content.Context;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.provider.Settings;

public final class WalkingSensor implements SensorEventListener {
    private static final WalkingSensor listener = new WalkingSensor();
    private static SensorManager manager;
    private static volatile int total = -1;

    public static boolean hasCounter(Context context) {
        SensorManager sensors = (SensorManager) context.getSystemService(Context.SENSOR_SERVICE);
        return sensors != null && sensors.getDefaultSensor(Sensor.TYPE_STEP_COUNTER) != null;
    }

    public static int start(Context context) {
        if (manager == null) {
            SensorManager sensors = (SensorManager) context.getSystemService(Context.SENSOR_SERVICE);
            if (sensors != null) {
                Sensor counter = sensors.getDefaultSensor(Sensor.TYPE_STEP_COUNTER);
                if (counter != null && sensors.registerListener(listener, counter, SensorManager.SENSOR_DELAY_NORMAL)) {
                    manager = sensors;
                }
            }
        }
        return Settings.Global.getInt(context.getContentResolver(), Settings.Global.BOOT_COUNT, -1);
    }

    public static int read() {
        return total;
    }

    public static void stop() {
        if (manager != null) {
            manager.unregisterListener(listener);
            manager = null;
        }
        total = -1;
    }

    @Override
    public void onSensorChanged(SensorEvent event) {
        total = (int) event.values[0];
    }

    @Override
    public void onAccuracyChanged(Sensor sensor, int accuracy) {
    }
}
