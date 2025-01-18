#!/bin/bash

# Get script directory
DIR=$(realpath "$(dirname "$0")")
echo "$(basename "$0")" in $DIR

# Wait for user to check Debian version
read -n 1 -s -r -p "Make sure a recent version of Debian is being used. Press any key to continue…"
echo

# Install curl if not already installed
if ! command -v curl &> /dev/null; then
    sudo apt update
    sudo apt install -y curl
fi

# Install Node.js if not already installed
if ! command -v node &> /dev/null; then
    curl -fsSL https://deb.nodesource.com/setup_lts.x | sudo -E bash - &&\
    sudo apt install -y nodejs
fi

# Install npm modules
pushd "$DIR/control-server"
npm install
popd

# Install Mono if not already installed
if ! command -v mono &> /dev/null; then
    sudo apt install -y ca-certificates gnupg

    # Add the Mono repository for Debian
    echo "deb https://download.mono-project.com/repo/debian stable-$(lsb_release -c | awk '{print $2}') main" | sudo tee /etc/apt/sources.list.d/mono-official-stable.list
    sudo gpg --homedir /tmp --no-default-keyring --keyring /usr/share/keyrings/mono-official-archive-keyring.gpg --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys 3FA7E0328081BFF6A14DA29AA6A19B38D3D831EF
    
    sudo apt update
    sudo apt install -y mono-complete
fi

# Wait for installation completion
read -n 1 -s -r -p "Installation complete. Press any key to continue…"
echo
