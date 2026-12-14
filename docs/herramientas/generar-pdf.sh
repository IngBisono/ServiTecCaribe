#!/usr/bin/env bash
# generar-pdf.sh - Convierte docs/documento/*.md (concatenados en orden alfabetico) en un PDF A4
# con los diagramas Mermaid renderizados localmente (mermaid.min.js + Chrome headless).
#
# Uso:  docs/herramientas/generar-pdf.sh [CARPETA_MD] [PDF_SALIDA]
#       (o variables ENTRADA_DIR y SALIDA_PDF; los argumentos tienen prioridad)
# Por defecto: entrada docs/documento/, salida docs/ServiTec-Documento-Diseno.pdf.
# Primera vez: cd docs/herramientas && npm install (si falta node_modules, el script lo instala).
# Requisitos: pandoc, google-chrome (o CHROME=/ruta), pdftotext/pdfinfo (poppler) para verificar.
set -euo pipefail

HERR_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOCS_DIR="$(cd "$HERR_DIR/.." && pwd)"

ENTRADA_DIR="$(realpath -m "${1:-${ENTRADA_DIR:-$DOCS_DIR/documento}}")"
SALIDA_PDF="$(realpath -m "${2:-${SALIDA_PDF:-$DOCS_DIR/ServiTec-Documento-Diseno.pdf}}")"
CHROME="${CHROME:-google-chrome}"
ESTILO_CSS="$HERR_DIR/estilo.css"
FILTRO_LUA="$HERR_DIR/mermaid-filtro.lua"
MERMAID_JS="$HERR_DIR/node_modules/mermaid/dist/mermaid.min.js"

die() { echo "ERROR: $*" >&2; exit 1; }

for cmd in pandoc "$CHROME"; do
  command -v "$cmd" >/dev/null 2>&1 || die "no se encuentra '$cmd'"
done
if [[ ! -f "$MERMAID_JS" ]]; then
  command -v npm >/dev/null 2>&1 || die "falta mermaid y no hay npm"
  echo "Instalando mermaid en $HERR_DIR ..."
  (cd "$HERR_DIR" && npm install --no-audit --no-fund)
fi
[[ -d "$ENTRADA_DIR" ]] || die "no existe la carpeta de entrada: $ENTRADA_DIR"

# 1. Localizar y concatenar los .md en orden alfabetico (C locale, estable).
mapfile -d '' ARCHIVOS < <(find "$ENTRADA_DIR" -maxdepth 1 -type f -name '*.md' -print0 | LC_ALL=C sort -z)
(( ${#ARCHIVOS[@]} > 0 )) || die "no hay archivos .md en $ENTRADA_DIR"

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

for f in "${ARCHIVOS[@]}"; do
  cat "$f"
  printf '\n\n'
done > "$TMP/documento.md"
echo "Concatenados ${#ARCHIVOS[@]} archivos de $ENTRADA_DIR"

# 2. Cabecera HTML con mermaid.min.js inline (sin CDN) y la inicializacion.
{
  printf '<script>\n'
  cat "$MERMAID_JS"
  printf '\n</script>\n'
  cat <<'HTML'
<script>
mermaid.initialize({ startOnLoad: true, theme: 'neutral' });
</script>
HTML
} > "$TMP/cabecera.html"

# 3. Markdown -> HTML5 standalone (CSS y resaltado de codigo incrustados);
#    el filtro Lua convierte ```mermaid en <pre class="mermaid">.
pandoc "$TMP/documento.md" -f markdown -t html5 --standalone --embed-resources \
  --css="$ESTILO_CSS" --highlight-style=pygments \
  --lua-filter="$FILTRO_LUA" --include-in-header="$TMP/cabecera.html" \
  -V lang=es --metadata pagetitle="ServiTec Caribe - Documento de diseno" \
  -o "$TMP/documento.html"

# 4. HTML -> PDF con Chrome headless. --virtual-time-budget deja tiempo a Mermaid para renderizar.
"$CHROME" --headless --no-sandbox --disable-gpu --no-first-run --disable-extensions \
  --user-data-dir="$TMP/perfil" --disable-background-networking --disable-component-update \
  --no-pdf-header-footer --virtual-time-budget=20000 \
  --print-to-pdf="$TMP/salida.pdf" "file://$TMP/documento.html" >"$TMP/chrome.log" 2>&1 \
  || { cat "$TMP/chrome.log" >&2; die "Chrome fallo al generar el PDF"; }
[[ -s "$TMP/salida.pdf" ]] || die "Chrome no genero el PDF"

# 5. Verificacion: un diagrama con error de sintaxis aparece como texto "Syntax error".
if command -v pdftotext >/dev/null 2>&1; then
  texto_pdf="$(pdftotext "$TMP/salida.pdf" -)"
  if grep -qi 'syntax error' <<<"$texto_pdf"; then
    die "algun diagrama Mermaid tiene errores de sintaxis (revisa el PDF temporal o el .md)"
  fi
fi

mkdir -p "$(dirname "$SALIDA_PDF")"
mv "$TMP/salida.pdf" "$SALIDA_PDF"
echo "PDF generado: $SALIDA_PDF"
