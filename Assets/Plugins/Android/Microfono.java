package com.elioravelobox.juegoar;

import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaRecorder;
import android.media.audiofx.AcousticEchoCanceler;
import android.media.audiofx.NoiseSuppressor;
import android.os.Process;

/**
 * Micrófono para hablar en las salas. Pide a Android la entrada de las llamadas, que quita el eco del altavoz: la de Unity no lo hace y
 * los demás se oirían a sí mismos. Graba en su propio hilo y Unity recoge el sonido con leer().
 */
public final class Microfono implements Runnable {
    private static final int HZ = 16000;

    // Lo último que se ha oído. Si Unity tarda en recogerlo, se pierde lo más viejo.
    private final short[] cola = new short[HZ];
    private int escritas;
    private int leidas;

    private AudioRecord grabadora;
    private AcousticEchoCanceler sinEco;
    private NoiseSuppressor sinRuido;
    private volatile boolean sigue = true;

    /** Null si el teléfono no deja grabar, por ejemplo en mitad de una llamada. */
    public static Microfono abrir() {
        int[] entradas = {
            MediaRecorder.AudioSource.VOICE_COMMUNICATION, MediaRecorder.AudioSource.VOICE_RECOGNITION, MediaRecorder.AudioSource.MIC
        };
        for (int entrada : entradas) {
            Microfono uno = new Microfono();
            if (uno.empezar(entrada)) return uno;
        }
        return null;
    }

    private boolean empezar(int entrada) {
        try {
            int minimo = AudioRecord.getMinBufferSize(HZ, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            if (minimo <= 0) return false;
            grabadora = new AudioRecord(entrada, HZ, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, Math.max(minimo, HZ / 2));
            if (grabadora.getState() != AudioRecord.STATE_INITIALIZED) {
                soltar();
                return false;
            }
            quitarEco(grabadora.getAudioSessionId());
            grabadora.startRecording();
            if (grabadora.getRecordingState() != AudioRecord.RECORDSTATE_RECORDING) {
                soltar();
                return false;
            }
        } catch (RuntimeException e) {
            // Sin permiso, o el micrófono está ocupado.
            soltar();
            return false;
        }
        new Thread(this, "Microfono").start();
        return true;
    }

    // No todos los teléfonos lo traen; sin ello se oye igual, pero con más eco.
    private void quitarEco(int sesion) {
        try {
            if (AcousticEchoCanceler.isAvailable()) sinEco = AcousticEchoCanceler.create(sesion);
            if (sinEco != null) sinEco.setEnabled(true);
            if (NoiseSuppressor.isAvailable()) sinRuido = NoiseSuppressor.create(sesion);
            if (sinRuido != null) sinRuido.setEnabled(true);
        } catch (RuntimeException e) {
            // El teléfono dice que lo tiene y luego falla.
        }
    }

    @Override
    public void run() {
        Process.setThreadPriority(Process.THREAD_PRIORITY_URGENT_AUDIO);
        short[] trozo = new short[320];
        while (sigue) {
            int n = grabadora.read(trozo, 0, trozo.length);
            if (n < 0) break;
            synchronized (cola) {
                for (int i = 0; i < n; i++) cola[(escritas + i) % cola.length] = trozo[i];
                escritas += n;
                if (escritas - leidas > cola.length) leidas = escritas - cola.length;
            }
        }
        soltar();
    }

    /** Las siguientes muestras, o null si todavía no hay tantas. */
    public short[] leer(int cuantas) {
        synchronized (cola) {
            if (escritas - leidas < cuantas) return null;
            short[] trozo = new short[cuantas];
            for (int i = 0; i < cuantas; i++) trozo[i] = cola[(leidas + i) % cola.length];
            leidas += cuantas;
            return trozo;
        }
    }

    /** Vuelve enseguida: el hilo suelta el micrófono al acabar lo que esté leyendo. */
    public void cerrar() {
        sigue = false;
    }

    private void soltar() {
        try {
            if (sinEco != null) sinEco.release();
            if (sinRuido != null) sinRuido.release();
            if (grabadora != null) grabadora.release();
        } catch (RuntimeException e) {
            // Ya estaba suelto.
        }
        sinEco = null;
        sinRuido = null;
        grabadora = null;
    }
}
