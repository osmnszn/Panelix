#!/bin/bash
# Kullanim: tests/calistir.sh /yol/Panelix.exe   (Mono gerekir)
set -e
cd "$(dirname "$0")"
mcs -r:System.Runtime.Serialization Testler.cs -out:/tmp/panelix-testler.exe
mono /tmp/panelix-testler.exe "$1"
