#!/bin/bash
# Panelix derleme (Mono mcs). Kullanim: ./build.sh [lib] <cikti klasoru>
# Not: 03.12.2026'da kaynak, 29.11 tarihli exe'den geri kazanildi (yorumlar kayip).
set -e
cd "$(dirname "$0")"
OUT="${2:-${1:-/tmp/panelix}}"; mkdir -p "$OUT"
# Derleme numarasi: 40 + commit sayisi (GitHub deposunun ilk commit'i = 41, 12.12.2026 surumuyle ayni)
N=$(( 40 + $(git rev-list --count HEAD 2>/dev/null || echo 0) ))
DT=$(date +%d.%m.%Y)
cat > src/Panelix/BuildInfo.cs <<EOF
namespace Panelix
{
	public static class BuildInfo
	{
		public const int Number = $N;
		public const string Date = "$DT";
	}
}
EOF
R=/usr/lib/mono/4.7.2-api
res="-resource:assets/diller.tsv,Panelix.Lang.diller.tsv -resource:assets/lisanslar.txt,Panelix.lisanslar.txt -resource:assets/icon.ico,Panelix.icon.ico -resource:assets/muzik.mp4,Panelix.muzik.mp4 -resource:assets/tasiyici.mp4,Panelix.tasiyici.mp4"
for f in assets/themes/*; do b=$(basename "$f"); res="$res -resource:$f,Panelix.Themes.$b"; done
for f in lib/*.dll; do b=$(basename "$f"); res="$res -resource:$f,Panelix.Lib.$b"; done
mcs -target:winexe -platform:x64 -unsafe -optimize+ ${WARN:-} -langversion:Latest -win32icon:assets/app.ico -lib:$R \
  -r:System.Windows.Forms.dll -r:System.dll -r:System.Drawing.dll -r:System.Core.dll -r:Microsoft.VisualBasic.dll \
  -r:System.Web.Extensions.dll -r:System.Management.dll -r:lib/LibreHardwareMonitorLib.dll \
  $res -out:"$OUT/Panelix.exe" $(find src -name '*.cs')
echo "Derlendi: $OUT/Panelix.exe ($(du -h "$OUT/Panelix.exe" | cut -f1))"
