using System;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Lista de armas: qué falta para ganar cada una y cuál llevar.</summary>
    public sealed class PantallaArmas : MonoBehaviour
    {
        const float AnchoLista = 1000f;

        ControlProgreso progreso;
        ConstructorUI ui;
        GameObject panel;
        Transform contenido;
        FiguraSoldado figura;
        // La que se está viendo en las manos del personaje, aunque falte ganarla.
        DatosArma vista;
        Text aviso;

        public void Construir(Transform lienzo, ControlProgreso progreso, ControlSala sala, Func<Task> abrirCamuflajes)
        {
            this.progreso = progreso;

            panel = new GameObject("Armas", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "lobby");
            figura = FiguraSoldado.Crear(panel.transform, 1340f, new Vector2(480f, -420f));
            figura.Rotular(36f);
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            raiz.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            raiz.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 40, 40);
            raiz = Contenedor(raiz.transform, "Columna", vertical: true);
            FijarAncho(raiz, AnchoLista);
            raiz.GetComponent<LayoutElement>().flexibleHeight = 1;
            ui.Texto(raiz.transform, "Armas", 60, Color.white, 90, FontStyle.Bold);
            ui.Texto(raiz.transform, "Cumple logros para ganarlas. Sirven con cualquier personaje.", 34, Color.white, 60);
            contenido = ListaDesplazable(raiz.transform);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 90);
            var pie = Contenedor(raiz.transform, "Pie", vertical: false, alto: 110);
            pie.GetComponent<HorizontalLayoutGroup>().spacing = 16;
            ui.Boton(pie.transform, "Camuflajes", Secundario, abrirCamuflajes, ancho: 420);
            ui.Boton(pie.transform, "Listo", Acento, () =>
            {
                panel.SetActive(false);
                return Task.CompletedTask;
            });
            panel.SetActive(false);

            progreso.AlCambiar += Pintar;
            sala.AlCambiar += () =>
            {
                if (sala.Sala is { Jugando: true })
                    panel.SetActive(false);
            };
        }

        public async Task AbrirAsync()
        {
            await progreso.CargarAsync();
            vista = progreso.Arma;
            Pintar();
            aviso.text = progreso.Armas.Length == 0 ? "Falta ejecutar 03_armas_y_logros.sql en Supabase." : "";
            panel.SetActive(true);
        }

        void Pintar()
        {
            foreach (Transform hijo in contenido)
                Destroy(hijo.gameObject);
            var elegida = vista ?? progreso.Arma;
            var suCamuflaje = System.Array.Find(progreso.Armas, l => l.clave == elegida.Clave)?.camuflaje;
            figura.Vestir(progreso.Personaje, elegida, CatalogoCamuflajes.Buscar(suCamuflaje), null);
            foreach (var logro in progreso.Armas)
                Fila(logro, CatalogoArmas.Buscar(logro.clave));
        }

        void Fila(Logro logro, DatosArma arma)
        {
            var datos = $"{arma.Tipo} · {arma.Cargador} balas · Daño {arma.Dano}";
            if (CatalogoCamuflajes.Buscar(logro.camuflaje) is { } camuflaje)
                datos += " · " + camuflaje.Nombre;
            (string, Color, Func<Task>) ver = ("Ver", Secundario, () =>
            {
                vista = arma;
                Pintar();
                return Task.CompletedTask;
            });
            if (!logro.ganada)
                ui.Fila(contenido, arma.Nombre, $"{arma.Tipo} · {logro.Descripcion}: {logro.llevas} de {logro.meta}", Apagado, ver);
            else if (arma == progreso.Arma)
                ui.Fila(contenido, arma.Nombre, datos + " · Equipada", Conectado, ver);
            else
                ui.Fila(contenido, arma.Nombre, datos, Apagado, ver,
                    ("Usar", Acento, () =>
                    {
                        vista = arma;
                        return progreso.EquiparArmaAsync(arma.Clave);
                    }));
        }
    }
}
