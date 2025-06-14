# 生存战争2.4 API联机版

[English](README_en.md)

本项目旨在给生存战争（Survivalcraft）API版加入联机功能。

尝试移植起床服务端


## 长期目标

- 局域网内支持4人流畅联机
- 跨网络联机也可以使用虚拟局域网（向日葵、蛤蟆吃）
- 允许生存模式，pvp
- 抛掷物，工具使用
- 同步家具设计，电路模拟
- 优化带宽使用

## 代码贡献规范

本项目的主分支是`main`分支，使用Visual Studio和`main`分支的项目可以生成一个适用于Windows平台的可执行文件，可以运行API联机版。

除`main`分支外，还有`android_udp`和`linux_udp`分支，分别生成安卓版和无界面的版本（不依赖于OpenTK，可以在linux运行）

贡献代码时只能修改`main`分支，更新`android_udp`和`linux_udp`分支只能使用
```
git merge main
```

请确保你只会向`main`分支推送没有bug的代码（或者至少是你认为没有bug）

### 新功能
如果要加入新功能，先从`main`分支创建一个新分支，以新功能的名字命名。

完成新功能后，创建pull request把新分支合并到`main`，新功能通过测试以后合并pull request。

### bug汇报和修复
发现bug后，通过创建Issue汇报bug（使用bug标签）

修复bug时如果改动较小可以直接commit到`main`分支，否则参照新功能的流程创建新分支和pull request。

如果你的commit与某个issue有关，请在commit消息里提及
