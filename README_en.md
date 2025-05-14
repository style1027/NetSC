# Survivalcraft Multiplayer Edition

> Branch: 2.4Multiplayer-Remaster-Dotnet - .NET Refactor Version

[中文](README.md)

This project aims to add multiplayer functionality to Survivalcraft.

## Planned Features List

- [x] Support for smooth multiplayer gameplay with up to 4 players on LAN
- [x] Virtual LAN support for cross-network multiplayer
- [x] Allow survival mode and PvP
- [ ] Throwable items and tool usage
- [x] Synchronize furniture design and circuit simulation
- [ ] Optimize bandwidth usage
- [x] Support server plugins

## How to Contribute Code?

Since participants in the project may not necessarily be professional software developers, it's important to first learn
how to use some essential tools before starting development. Here is a brief explanation; if you need further learning,
please seek out more professional tutorials. Below are the development tools you must understand before beginning
development.

### Version Control Tool - Git

Git is a tool for version management and collaboration. This project uses Git repositories for code management and
maintenance, so you will need to prepare and install Git tools first.

1. Download and install Git: [Download Link](https://git-scm.com/downloads)

2. Register a Gitee account. Please follow the instructions on the official Gitee website to create your account.

3. Fork the [sc2.2network](https://gitee.com/devicess/sc2.2network/tree/2.4Multiplayer-Remaster-Dotnet/) repository into
   your own repository.

4. Clone the code repository: Navigate to an appropriate folder (where you want to store the code repository),
   right-click and select `Git Bash Here`. A command line tool will open.
   Copy the following command and paste it into the terminal, then press Enter to clone the repository into the current
   folder.

   ```bash
   # Remember to replace gitee-user-name with your actual Gitee username
   git clone -b 2.4Multiplayer-Remaster-Dotnet https://gitee.com/gitee-user-name/sc2.2network.git
   ```
5. Submitting code: You can submit code changes using an IDE, but you can also do this directly through the command
   line:

   ```bash
    # Track all changes in the current directory
    git add .
    # Commit the changes to your local repository, "Commit Message" should describe what was changed
    git commit -m "Commit Message"
    # Push the changes to the remote repository hosted on Gitee
    git push
    ```
6. Submit a Pull Request (PR): On the Gitee repository page, click on Contribute Code to create a PR and wait for review
   and merging.

> Git is a powerful tool, and its capabilities extend far beyond what's shown here. If interested, please refer to
> dedicated tutorials for deeper learning.

### Programming Language - C#

The project is written in C#, so it is necessary to have a basic understanding of this programming language. Below are
some beginner tutorial resources for learning C#, for reference only:

- [Microsoft Official Documentation](https://learn.microsoft.com/zh-cn/dotnet/csharp/tour-of-csharp/)
- [Runoob Tutorial](https://www.runoob.com/csharp/csharp-tutorial.html)

### Integrated Development Environment (IDE)

1. Setting up the development environment can be tricky. Below are the requirements for setting up the environment on
   your machine to meet the project's needs.

2. Install the .NET SDK: The project runs on the .NET 9 runtime, so you need to install the corresponding SDK first.
   Download link: [.NET 9 Download](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)
   Once downloaded, double-click the installer and proceed with installation.

3. Install Visual Studio (referred to as VS below). Download
   link: [Download Visual Studio](https://visualstudio.microsoft.com/zh-hans/downloads/)
   Install workloads: When installing VS, you'll be prompted to choose workloads. We recommend selecting Desktop
   Development and .NET MAUI workloads. Note that these two workloads may occupy a significant amount of disk space (10~
   20GB), so make sure there's enough free space available.

4. Open VS, select "Open an existing solution," navigate to the file named `SCNETWORK.sln` in your cloned repository (
   the `.sln` extension might not always be visible), and open it.
