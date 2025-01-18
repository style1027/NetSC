#get script directory
DIR=$(realpath "$(dirname "$0")")
echo "$(basename "$0")" in $DIR
#wait installed dependencies
read -n 1 -s -r -p "Make sure Mono is installed. Press any key to continue…"
echo
#start
mono "$DIR/LinuxTerminalEntry.exe"
