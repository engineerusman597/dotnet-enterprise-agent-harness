#!/usr/bin/env bash
set -eu
exec 3<>/dev/tcp/127.0.0.1/8080
printf 'GET %s HTTP/1.0\r\nHost: localhost\r\nConnection: close\r\n\r\n' "$1" >&3
IFS=' ' read -r _ status _ <&3
[[ "$status" == 200 ]]
