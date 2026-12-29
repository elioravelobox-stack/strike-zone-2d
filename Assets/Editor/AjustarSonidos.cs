using UnityEditor;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Ajusta los sonidos al importarlos: la música se lee poco a poco, para no ocupar memoria,
    /// y los disparos quedan listos para sonar sin retraso.
    /// </summary>
    sealed class AjustarSonidos : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            var importador = (AudioImporter)assetImporter;
            var ajustes = importador.defaultSampleSettings;
            if (assetPath.StartsWith("Assets/Resources/Musica/"))
            {
                ajustes.loadType = AudioClipLoadType.Streaming;
                ajustes.compressionFormat = AudioCompressionFormat.Vorbis;
                ajustes.quality = 0.6f;
            }
            else if (assetPath.StartsWith("Assets/Resources/Sonidos/"))
            {
                ajustes.loadType = AudioClipLoadType.DecompressOnLoad;
                // Ocupa la sexta parte en la app; al abrirla se descomprime entero, así que sigue sonando sin retraso.
                ajustes.compressionFormat = AudioCompressionFormat.Vorbis;
                ajustes.quality = 0.85f;
            }
            else
            {
                return;
            }
            importador.defaultSampleSettings = ajustes;
        }
    }
}
