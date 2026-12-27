package com.elioravelobox.juegoar;

import android.app.Activity;
import android.graphics.ImageFormat;
import android.graphics.SurfaceTexture;
import android.hardware.Camera;
import android.os.Handler;
import android.os.HandlerThread;
import java.io.IOException;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.util.List;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

/**
 * Cámara trasera con la API antigua de Android, que admiten todos los teléfonos. Trabaja en su propio hilo, así que
 * nunca para el juego. Unity recoge las imágenes con tomar().
 */
@SuppressWarnings("deprecation")
public final class CamaraClasica implements Camera.PreviewCallback, Camera.ErrorCallback {
    // Unity puede tardar en soltar la cámara: mientras tanto no se deja abrir.
    private static final int INTENTOS = 12;
    private static final int MS_ENTRE_INTENTOS = 250;
    private static final int MS_PARA_CERRAR = 1500;

    // Nadie dibuja en esta textura, pero Android exige una para entregar imágenes.
    private static final int TEXTURA_SIN_USO = 10;

    private final Activity actividad;
    private final int anchoPedido;
    private final int altoPedido;
    private final HandlerThread hilo = new HandlerThread("CamaraClasica");
    private final Handler cola;

    // Una se escribe, otra espera a Unity y otra la está leyendo Unity.
    private final ByteBuffer[] imagenes = new ByteBuffer[3];
    private int escribiendo = 0;
    private int lista = 1;
    private int leyendo = 2;
    private boolean nueva;

    private Camera camara;
    private SurfaceTexture superficie;
    private int[] fila;
    private volatile boolean abierta;
    private volatile int ancho;
    private volatile int alto;
    private volatile int orientacion;
    private volatile String error = "";
    private boolean conPocaLuz;

    public CamaraClasica(Activity actividad, int ancho, int alto) {
        this.actividad = actividad;
        anchoPedido = ancho;
        altoPedido = alto;
        hilo.start();
        cola = new Handler(hilo.getLooper());
    }

    public void abrir() {
        abierta = true;
        cola.post(() -> intentar(INTENTOS));
    }

    /** Vuelve cuando la cámara ya está libre para otro. */
    public void cerrar() {
        abierta = false;
        CountDownLatch libre = new CountDownLatch(1);
        cola.post(() -> {
            soltar();
            libre.countDown();
        });
        try {
            libre.await(MS_PARA_CERRAR, TimeUnit.MILLISECONDS);
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
        }
    }

    /** Deja entrar más luz, aunque la imagen vaya menos fluida, o vuelve a lo normal. */
    public void pocaLuz(boolean si) {
        cola.post(() -> {
            conPocaLuz = si;
            if (camara == null) {
                return;
            }
            try {
                Camera.Parameters ajustes = camara.getParameters();
                elegirLuz(ajustes);
                camara.setParameters(ajustes);
            } catch (RuntimeException e) {
                // Este teléfono no deja cambiarlo con la cámara en marcha: sigue como estaba.
                error = String.valueOf(e.getMessage());
            }
        });
    }

    public void terminar() {
        cerrar();
        hilo.quitSafely();
    }

    /** Posición de la última imagen, que no cambiará hasta la próxima llamada, o -1 si no hay ninguna nueva. */
    public synchronized int tomar() {
        if (!nueva) {
            return -1;
        }
        nueva = false;
        int libre = leyendo;
        leyendo = lista;
        lista = libre;
        return leyendo;
    }

    /** Píxeles RGBA empezando por la fila de abajo, como los espera Unity. */
    public ByteBuffer imagen(int indice) {
        return imagenes[indice];
    }

    public int ancho() {
        return ancho;
    }

    public int alto() {
        return alto;
    }

    public String error() {
        return error;
    }

    /** Grados que hay que girar la imagen a la derecha para verla derecha con la pantalla como está ahora. */
    public int giro() {
        int pantalla = actividad.getWindowManager().getDefaultDisplay().getRotation() * 90;
        return (orientacion - pantalla + 360) % 360;
    }

    private void intentar(int quedan) {
        if (!abierta || camara != null) {
            return;
        }
        try {
            // Si no se deja abrir con los ajustes de luz y enfoque, a mitad de los intentos se prueba sin ellos.
            preparar(quedan > INTENTOS / 2);
            error = "";
        } catch (IOException | RuntimeException e) {
            error = String.valueOf(e.getMessage());
            soltar();
            if (quedan > 1) {
                cola.postDelayed(() -> intentar(quedan - 1), MS_ENTRE_INTENTOS);
            }
        }
    }

    private void preparar(boolean conAjustes) throws IOException {
        int id = buscarTrasera();
        camara = Camera.open(id);
        camara.setErrorCallback(this);

        Camera.Parameters ajustes = camara.getParameters();
        Camera.Size tamano = elegirTamano(ajustes.getSupportedPreviewSizes());
        ajustes.setPreviewSize(tamano.width, tamano.height);
        ajustes.setPreviewFormat(ImageFormat.NV21);
        if (conAjustes) {
            elegirLuz(ajustes);
            elegirEnfoque(ajustes);
        }
        camara.setParameters(ajustes);

        fila = new int[tamano.width];
        for (int i = 0; i < imagenes.length; i++) {
            if (imagenes[i] == null) {
                imagenes[i] = ByteBuffer.allocateDirect(tamano.width * tamano.height * 4).order(ByteOrder.nativeOrder());
            }
        }
        ancho = tamano.width;
        alto = tamano.height;

        superficie = new SurfaceTexture(TEXTURA_SIN_USO);
        camara.setPreviewTexture(superficie);
        int bytes = tamano.width * tamano.height * ImageFormat.getBitsPerPixel(ImageFormat.NV21) / 8;
        camara.addCallbackBuffer(new byte[bytes]);
        camara.addCallbackBuffer(new byte[bytes]);
        camara.setPreviewCallbackWithBuffer(this);
        camara.startPreview();
    }

    private int buscarTrasera() {
        Camera.CameraInfo datos = new Camera.CameraInfo();
        for (int id = 0; id < Camera.getNumberOfCameras(); id++) {
            Camera.getCameraInfo(id, datos);
            if (datos.facing == Camera.CameraInfo.CAMERA_FACING_BACK) {
                orientacion = datos.orientation;
                return id;
            }
        }
        throw new RuntimeException("sin cámara trasera");
    }

    private Camera.Size elegirTamano(List<Camera.Size> tamanos) {
        Camera.Size mejor = null;
        long menor = Long.MAX_VALUE;
        for (Camera.Size tamano : tamanos) {
            long diferencia = Math.abs(tamano.width - anchoPedido) + Math.abs(tamano.height - altoPedido);
            if (diferencia < menor) {
                menor = diferencia;
                mejor = tamano;
            }
        }
        return mejor;
    }

    private void elegirLuz(Camera.Parameters ajustes) {
        elegirVelocidad(ajustes, conPocaLuz);
        // Un punto más de exposición, si el teléfono lo admite.
        int maximo = ajustes.getMaxExposureCompensation();
        if (maximo > 0) {
            int pasos = conPocaLuz ? Math.round(1f / ajustes.getExposureCompensationStep()) : 0;
            ajustes.setExposureCompensation(Math.min(pasos, maximo));
        }
    }

    // Hasta 30 imágenes por segundo, y las menos posibles cuando falta luz: así la cámara tiene tiempo de recogerla.
    // Con poca luz se prefieren las velocidades que bajan más, aunque nunca pasen de 15.
    private static void elegirVelocidad(Camera.Parameters ajustes, boolean conPocaLuz) {
        List<int[]> rangos = ajustes.getSupportedPreviewFpsRange();
        if (rangos == null) {
            return;
        }
        int[] mejor = null;
        for (int[] rango : rangos) {
            int minimo = rango[Camera.Parameters.PREVIEW_FPS_MIN_INDEX];
            int maximo = rango[Camera.Parameters.PREVIEW_FPS_MAX_INDEX];
            if (maximo > 30000 || (conPocaLuz && maximo < 14000)) {
                continue;
            }
            boolean gana = mejor == null
                || (conPocaLuz
                    ? minimo < mejor[0] || (minimo == mejor[0] && maximo > mejor[1])
                    : maximo > mejor[1] || (maximo == mejor[1] && minimo < mejor[0]));
            if (gana) {
                mejor = new int[] {minimo, maximo};
            }
        }
        if (mejor != null) {
            ajustes.setPreviewFpsRange(mejor[0], mejor[1]);
        }
    }

    private static void elegirEnfoque(Camera.Parameters ajustes) {
        List<String> modos = ajustes.getSupportedFocusModes();
        for (String modo : new String[] {
            Camera.Parameters.FOCUS_MODE_CONTINUOUS_VIDEO, Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE
        }) {
            if (modos != null && modos.contains(modo)) {
                ajustes.setFocusMode(modo);
                return;
            }
        }
    }

    private void soltar() {
        if (camara != null) {
            try {
                camara.setErrorCallback(null);
                camara.setPreviewCallbackWithBuffer(null);
                camara.stopPreview();
            } catch (RuntimeException e) {
                error = String.valueOf(e.getMessage());
            }
            camara.release();
            camara = null;
        }
        if (superficie != null) {
            superficie.release();
            superficie = null;
        }
    }

    @Override
    public void onPreviewFrame(byte[] datos, Camera origen) {
        if (datos == null || origen != camara) {
            return;
        }
        convertir(datos, ancho, alto, fila, imagenes[escribiendo]);
        synchronized (this) {
            int libre = lista;
            lista = escribiendo;
            escribiendo = libre;
            nueva = true;
        }
        origen.addCallbackBuffer(datos);
    }

    @Override
    public void onError(int codigo, Camera origen) {
        error = "fallo " + codigo;
        soltar();
        if (abierta) {
            cola.postDelayed(() -> intentar(INTENTOS), MS_ENTRE_INTENTOS);
        }
    }

    /** Pasa de NV21 (brillo, y color a la mitad de detalle) a RGBA, con la fila de abajo primero. */
    static void convertir(byte[] nv21, int ancho, int alto, int[] fila, ByteBuffer destino) {
        java.nio.IntBuffer salida = destino.asIntBuffer();
        int colores = ancho * alto;
        for (int y = 0; y < alto; y++) {
            int brillo = y * ancho;
            int color = colores + (y >> 1) * ancho;
            int rojo = 0;
            int verde = 0;
            int azul = 0;
            for (int x = 0; x < ancho; x++) {
                if ((x & 1) == 0) {
                    int v = (nv21[color + x] & 0xff) - 128;
                    int u = (nv21[color + x + 1] & 0xff) - 128;
                    rojo = (1436 * v) >> 10;
                    verde = (352 * u + 731 * v) >> 10;
                    azul = (1815 * u) >> 10;
                }
                int luz = nv21[brillo + x] & 0xff;
                fila[x] = 0xff000000 | limitar(luz + azul) << 16 | limitar(luz - verde) << 8 | limitar(luz + rojo);
            }
            salida.position((alto - 1 - y) * ancho);
            salida.put(fila, 0, ancho);
        }
    }

    private static int limitar(int valor) {
        return valor < 0 ? 0 : Math.min(valor, 255);
    }
}
