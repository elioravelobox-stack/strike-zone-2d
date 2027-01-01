#!/bin/bash
# Publica Builds/JuegoAR.apk en la rama "apk" y avisa a la app de que hay versión nueva.
# Uso, desde la carpeta del proyecto y con los cambios ya guardados en main: bash Herramientas/publicar.sh
#
# version.json apunta al APK de un commit concreto: así, aunque GitHub tarde unos minutos en refrescar el
# enlace de siempre, el botón "Actualizar" de la app nunca descarga la versión vieja.
#
# GitHub no admite archivos de más de 100 MiB dentro de git. Si el APK pasa de ahí va a su almacén de archivos
# grandes (Git LFS): el enlace de siempre sigue valiendo, pero las descargas gastan el cupo gratis de 10 GB al
# mes. Al acabarse no se cobra nada: GitHub deja de servirlo hasta el mes siguiente.
set -e
REPO=elioravelobox-stack/strike-zone-2d
APK=Builds/JuegoAR.apk
FIRMA=$'\n\nCo-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>'

version=$(sed -n 's/^  bundleVersion: //p' ProjectSettings/ProjectSettings.asset | tr -d '\r')
git fetch -q origin
if [ "$(git rev-parse origin/apk)" != "$(git rev-parse refs/heads/apk)" ] || [ -n "$(git log --oneline main..origin/main)" ]; then
  echo "GitHub tiene cambios que faltan aquí. No se publica nada."
  exit 1
fi

# guardar <mensaje> <contenido de la rama>: añade un commit a la rama apk sin tocar los archivos del proyecto.
guardar() {
  local arbol
  arbol=$(printf "$2" | git mktree)
  git update-ref refs/heads/apk "$(git commit-tree "$arbol" -p refs/heads/apk -m "$1$FIRMA")"
}

# Recién compilado puede pasarse por poco: comprimirlo mejor tarda un cuarto de hora y quita un 3 %, así que
# solo se intenta cuando con eso puede caber.
bytes=$(stat -c %s "$APK")
if [ "$bytes" -gt 104857600 ] && [ "$bytes" -lt 110000000 ]; then
  node Herramientas/encoger.js "$APK"
  bytes=$(stat -c %s "$APK")
fi
atributos=
if [ "$bytes" -gt 104857600 ]; then
  apk=$(git lfs clean "$APK" < "$APK" | git hash-object -w --stdin)
  atributos=$(printf 'JuegoAR.apk filter=lfs diff=lfs merge=lfs -text\n' | git hash-object -w --stdin)
  git lfs push --object-id origin "$(git cat-file blob "$apk" | sed -n 's/^oid sha256://p')"
  donde="https://media.githubusercontent.com/media/$REPO"
else
  apk=$(git hash-object -w --no-filters "$APK")
  donde="https://raw.githubusercontent.com/$REPO"
fi
atributos="${atributos:+100644 blob $atributos\t.gitattributes\n}"
json_viejo=$(git rev-parse -q --verify refs/heads/apk:version.json || true)
guardar "APK $version" "${atributos}100644 blob $apk\tJuegoAR.apk\n${json_viejo:+100644 blob $json_viejo\tversion.json\n}"

url="$donde/$(git rev-parse refs/heads/apk)/JuegoAR.apk"
json=$(printf '{"version":"%s","apk":"%s","bytes":%s}\n' "$version" "$url" "$bytes" | git hash-object -w --stdin)
guardar "Anuncia la versión $version" "${atributos}100644 blob $apk\tJuegoAR.apk\n100644 blob $json\tversion.json\n"

git push origin main apk
git show refs/heads/apk:version.json
