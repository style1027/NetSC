# 生存战争 联机版

> 分支: 2.4Multiplayer-Remaster-Dotnet Dotnet 重构版

[English](README_en.md)

本项目旨在给生存战争（Survivalcraft）加入联机功能。

## 计划功能列表

- [x] 局域网内支持4人流畅联机
- [x] 跨网络联机也可以使用虚拟局域网
- [x] 允许生存模式，pvp
- [ ] 抛掷物，工具使用
- [x] 同步家具设计，电路模拟
- [ ] 优化带宽使用
- [x] 支持服务端插件

## 如何贡献代码？

由于参与项目的人员可能并非是从事软件开发工作的专业人员，在进行开发之前，首先需要学习如何使用一些必要的工具，这里只在简要说明，如果需要进一步的学习
请自行寻找更加专业的教程进行学习。下面是开始开发前必须要了解的开发工具。

### 版本管理工具 Git

Git 是项目版本管理和协作的工具，本项目通过 Git 仓储对项目代码进行管理和维护，因此首先需要准备 Git 工具。

1. 下载并安装 Git: [下载链接](https://git-scm.com/downloads)

2. 注册 Gitee 账号，请根据 Gitee 官网的引导自行注册 Gitee 账号。

3. Fork [sc2.2network](https://gitee.com/devicess/sc2.2network/tree/2.4Multiplayer-Remaster-Dotnet/) 仓库到自己的仓库

4. 克隆代码仓库：在合适的文件夹下（保存代码仓库的位置），点击鼠标右键选择 `git bash here`，此时将会打开一个命令行工具，
   复制如下命令并粘贴到命令行中，回车运行即可将代码仓库克隆到当前文件夹。

   ```bash
   # 注意将 gitee-user-name 替换成自己的 gitee 用户名
   git clone -b 2.4Multiplayer-Remaster-Dotnet https://gitee.com/gitee-user-name/sc2.2network.git
   ```

5. 提交代码: 提交代码可以通过 IDE 协助完成，但是可以直接通过命令行工具运行命令提交代码，具体操作如下。

   ```bash
   # 追踪当前目录的变更
   git add .
   # 提交当前变更到本地仓储，CommitMessage 是本次修改的说明
   git commint -m"Commit Message"
   # 推送到远程仓库，也就是托管在 Gitee 上的代码仓库
   git push
   ```

6. 提交 PR 合并请求，在 Gitee 的仓库页面，点击 `贡献代码` 创建 PR，等待审核和合并即可~。

> Git 是一个强大的工具，它的能力不止于此，如果感兴趣，请自行查找教程深入学习。

### 开发语言 C#

项目使用 C# 语言编写, 需要对该编程语言有一定的了解，下面是一些学习 C# 的基础教程网站，仅供参考。

- [Microsoft 官方文档](https://learn.microsoft.com/zh-cn/dotnet/csharp/tour-of-csharp/)
- [菜鸟教程](https://www.runoob.com/csharp/csharp-tutorial.html)

### 集成开发环境 IDE

如何配置开发环境是一个棘手的问题，下面的将说明需要在自己的电脑上准备哪些环境以满足项目的运行要求。

1. 安装 Dotnet SDK, 项目使用 Dotnet 9 运行时，因此需要先安装
   SDK，下载链接: [下载 Dotnet 9](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)
   下载完成双击安装即可。

2. 安装 Visual Studio（以下简称 VS），下载链接：[下载 Visual Studio](https://visualstudio.microsoft.com/zh-hans/downloads/)

3. 安装工作负载， 使用 VS 进行开发，在安装是会要求选择工作负载，我们需要选择 `桌面开发`，以及 `MAUI`
   工作负载，注意这两个工作负载安装后会占用较大的磁盘空间（10~20G），
   请保证有足够的空间安装工作负载。

4. 打开 VS，选择打开已有的解决方案，找到代码仓库中 `SCNETWORK.sln` 的文件(后缀名可能不显示)，选中打开即可。

好了，到此，基本的开发环境就准备好了，但是要实现功能并完成开发，还有许多内容需要学习，继续加油吧。
