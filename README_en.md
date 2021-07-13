# Survivalcraft 2.2 API Multiplayer Mod

This project aims to add multiplayer across network to the sandbox game "Survivalcraft".

## Long Term Goals

- 4-people multiplayer in LAN with no lag
- multiplayer across internet is also possible via VPNs
- implement full featured survival mode, including:
    - health and combat system
    - placing and digging blocks
    - inventories
    - tools and projectiles
    - sickness
    - sleep
- implement furnitures
- implement electricity
- improve bandwidth usage

## How to Contribute

The `main` branch is the Windows version of this project, you can compile it to a Windows
 executable using Visual Studio. 

Except `main` branch, there is also `android_udp` branch, which generatea an Android version,
 and `linux_udp` branch, which generates a version with only a Terminal interface (it does not
 depend on OpenTK; therefore it can be run on linux using mono). 

You should only contribute to `main` branch, in order to update `android_udp` and `linux_udp` branch, use
```
git merge main
```

Make sure you push code with no bugs to `main` (or at least you think there is no bug). 

### New Feature
To propose a new feature, create an issue with `feature` tag. 

To implement a new feature, create a new branch with the name of the feature from `main`,
 and implement the feature on the branch. 

Once you have finished the new feature, create a pull request from your branch to `main`.
 It will be merged to `main` after testing. 

### bug汇报和修复
Once you find a bug, report it using an issue with the `bug` tag. 

If your pull request is related to an issume, please mention it in the message. 
