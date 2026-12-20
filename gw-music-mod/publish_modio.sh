#!/usr/bin/env bash
# publish_modio.sh <mod id or @name> <zip> <version> <changelog>
# Uploads a new file to a Space Engineers mod on mod.io and makes it the live one. Needs MODIO_TOKEN (OAuth, write).
set -euo pipefail
mod="$1"; zip="$2"; version="$3"; changelog="$4"
code=$(curl -sS -o /tmp/modio.json -w '%{http_code}' -X POST \
  "https://api.mod.io/v1/games/@spaceengineers/mods/${mod}/files" \
  -H "Authorization: Bearer ${MODIO_TOKEN}" -H "Accept: application/json" \
  -F "filedata=@${zip}" --form-string "version=${version}" --form-string "changelog=${changelog}" --form-string "active=true")
echo "mod.io answered HTTP $code"
python3 -c "import json;d=json.load(open('/tmp/modio.json'));print({k:d.get(k) for k in ('id','version','filename','error') if k in d})" || cat /tmp/modio.json
[ "$code" = "201" ]
