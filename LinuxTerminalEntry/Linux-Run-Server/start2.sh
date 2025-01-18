#!/bin/bash

# Get script directory
DIR=$(realpath "$(dirname "$0")")
echo "$(basename "$0")" in $DIR

# Wait for user to ensure dependencies are installed
read -n 1 -s -r -p "Make sure dependencies are installed. Press any key to continue…"
echo

# Ensure Node.js is installed
if ! command -v node &> /dev/null; then
    echo "Node.js is not installed. Please install Node.js first."
    exit 1
fi

# Start the Node.js server and log output
LOG_FILE="$DIR/control-server/control-server-$(date +%Y-%m-%dT%H-%M-%S%z).csv"

echo "Starting control server..."
sudo node "$DIR/control-server/control-server.js" | tee "$LOG_FILE"

echo "Server started and output is being logged to $LOG_FILE"
