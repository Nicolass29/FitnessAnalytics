#!/bin/sh
set -eu

if [ "${RAILWAY_VOLUME_MOUNT_PATH:-}" = /var/lib/fitnessanalytics ]; then
    export Hosting__DataProtectionKeysDirectory=/var/lib/fitnessanalytics/keys
    install -d -m 0700 -o app -g app "$Hosting__DataProtectionKeysDirectory"
fi

exec setpriv --reuid=app --regid=app --init-groups --no-new-privs \
    ./FitnessAnalytics.Server --urls "http://[::]:${PORT:-8080}"
