#!/bin/bash
# shot.sh THEME SEED MOOD FI FJ W H PPU OUT
set -e
cd /tmp/nchk && dotnet bin/Debug/net8.0/nchk.dll $1 $2 $3 $4 $5 /tmp/ns/scene.bin | tail -1
cd /tmp/ns && timeout 900 python3 /home/claude/frames/ns/render.py /tmp/ns/scene.bin /tmp/ns/shot $6 $7 $8 2>&1 | grep -i "error\|Traceback" || true
python3 /home/claude/frames/ns/post.py /tmp/ns/shot $9 ${10:-3}
