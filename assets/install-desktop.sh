#!/bin/sh
SCRIPT=$(readlink -f "$0")
SCRIPTPATH=$(dirname "$SCRIPT")
SHARED_DIR=$(systemd-path user-shared)

if [[ -z "$SCRIPTPATH" ]]; then
   echo "scriptpath is empty"
   exit 1
fi

if [[ -z "$SHARED_DIR" ]]; then
   echo "user-shared not found"
   exit 1
fi

if ! command -v desktop-file-install ; then
    echo "command desktop-file-install not available"
    exit 1
fi

desktop-file-install --dir=$SHARED_DIR/applications \
    --set-key=Exec --set-value=$SCRIPTPATH/Amsel.Avalonia \
    ./Amsel.desktop

# TODO xdg-icon-resource does not support installing svgs yet
# xdg-icon-resource install --size scalable Amsel.svg Amsel
mkdir -p $SHARED_DIR/icons/hicolor/scalable/apps/
cp ./Amsel.svg $SHARED_DIR/icons/hicolor/scalable/apps/
