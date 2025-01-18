#get script directory
DIR=$(realpath "$(dirname "$0")")
echo "$(basename "$0")" in $DIR
#wait installed dependencies
read -n 1 -s -r -p "Make sure dependencies are installed. Press any key to continue…"
echo
#start
sudo node "$DIR/control-server/control-server.js" | tee "$DIR/control-server/control-server-$(date +%Y-%m-%dT%H-%M-%S%z).csv"