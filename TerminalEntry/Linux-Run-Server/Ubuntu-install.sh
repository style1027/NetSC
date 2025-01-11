#get script directory
DIR=$(realpath "$(dirname "$0")")
echo "$(basename "$0")" in $DIR
#wait installed dependencies
read -n 1 -s -r -p "Make sure a recent version of Ubuntu is being used. Press any key to continue…"
echo
#install curl
sudo apt update
sudo apt install -y curl
#install node.js
curl -fsSL https://deb.nodesource.com/setup_lts.x | sudo -E bash - &&\
sudo apt-get install -y nodejs
#install npm modules
pushd "$DIR/control-server"
npm i
popd
#install mono
sudo apt install -y ca-certificates gnupg
sudo gpg --homedir /tmp --no-default-keyring --keyring /usr/share/keyrings/mono-official-archive-keyring.gpg --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys 3FA7E0328081BFF6A14DA29AA6A19B38D3D831EF
echo "deb [signed-by=/usr/share/keyrings/mono-official-archive-keyring.gpg] https://download.mono-project.com/repo/ubuntu stable-focal main" | sudo tee /etc/apt/sources.list.d/mono-official-stable.list
sudo apt update
sudo apt install -y mono-complete
#wait installed dependencies
read -n 1 -s -r -p "Installation complete. Press any key to continue…"
echo