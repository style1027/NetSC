#!/bin/bash

# 检查是否安装了 Docker 或 Podman
if command -v docker &> /dev/null; then
    CONTAINER_RUNTIME="docker"
elif command -v podman &> /dev/null; then
    CONTAINER_RUNTIME="podman"
else
    echo "未在环境中找到 Docker 或者 Podman，请先安装 Docker 或者 Podman"
    exit 1
fi

# 检查是否安装了 Docker Compose 或 Podman Compose
if command -v docker-compose &> /dev/null; then
    COMPOSE_RUNTIME="docker-compose"
elif command -v podman-compose &> /dev/null; then
    COMPOSE_RUNTIME="podman-compose"
else
    COMPOSE_RUNTIME=""
fi

# 镜像名称和版本
SC_IMAGE_NAME="registry.cn-hangzhou.aliyuncs.com/yunus4832/sc-server:2.4.0"
SC_CONTAINER_NAME="sc-server"
SC_COMMAND_FIFO_NAME="command-fifo"

# 容器 Compose 文件
SC_COMPOSE_FILE="docker-compose.yaml"

# 数据目录
DATA_DIR="ScData"

# 初始化容器运行需要挂载的目录和配置文件
function init() {
    # 创建程序数据目录
    echo "创建程序数据目录"
    mkdir -p "$DATA_DIR/Bugs" \
             "$DATA_DIR/CharacterSkins" \
             "$DATA_DIR/Configs" \
             "$DATA_DIR/FurniturePacks" \
             "$DATA_DIR/NetMods" \
             "$DATA_DIR/Plugins" \
             "$DATA_DIR/TexturePacks" \
             "$DATA_DIR/Worlds" || {
        echo "创建数据目录失败"
        return 1
    }

    # 创建 Fifo 用于和程序交互
    mkfifo "$DATA_DIR/$SC_COMMAND_FIFO_NAME"

    # 初始化配置文件
    SERVER_SETTING_FILE="$DATA_DIR/ServerSetting.json"
    echo "初始化配置文件: $SERVER_SETTING_FILE"
    cat <<EOF > "$SERVER_SETTING_FILE"
{
  "CheckLogin": false,
  "UserName": "default_username",
  "Password": "default_password",
  "Code": "",
  "Autorun": true,
  "AutoGenerateWorld": true,
  "WorldPath": "app:/Worlds/ScWorld",
  "WorldName": "ScWorld",
  "WorldSeed": "yunus",
  "WorldNeedLogin": false,
  "WorldPassword": "",
  "WorldKeywordBlocking": "",
  "WorldMaxPlayers": 20,
  "WorldDaySpeed": 1,
  "WorldRecoverySpeed": 1,
  "WorldDisableBlocks": "",
  "RandomSpawnPosition": false,
  "GameMode": 1
}
EOF

    # 检查配置文件是否成功生成
    if [[ $? -eq 0 ]]; then
        echo "配置文件初始化成功"
    else
        echo "配置文件初始化失败"
        return 1
    fi
}

# 拉取镜像
function pullImage() {
    echo "检查镜像 $SC_IMAGE_NAME 是否已存在"
    if $CONTAINER_RUNTIME inspect "$SC_IMAGE_NAME" &> /dev/null; then
        echo "镜像 $SC_IMAGE_NAME 已存在，跳过拉取"
    else
        echo "使用 $CONTAINER_RUNTIME 拉取镜像 $SC_IMAGE_NAME"
        if $CONTAINER_RUNTIME pull "$SC_IMAGE_NAME"; then
            echo "镜像拉取成功"
        else
            echo "镜像拉取失败"
            return 1
        fi
    fi
}

# 直接运行容器
function runContainerDirectly() {
    $CONTAINER_RUNTIME run -d \
        --name "$SC_CONTAINER_NAME" \
        -v "$(pwd)/$DATA_DIR/Bugs:/sc-server/Bugs" \
        -v "$(pwd)/$DATA_DIR/CharacterSkins:/sc-server/CharacterSkins" \
        -v "$(pwd)/$DATA_DIR/Configs:/sc-server/Configs" \
        -v "$(pwd)/$DATA_DIR/FurniturePacks:/sc-server/FurniturePacks" \
        -v "$(pwd)/$DATA_DIR/NetMods:/sc-server/NetMods" \
        -v "$(pwd)/$DATA_DIR/Plugins:/sc-server/Plugins" \
        -v "$(pwd)/$DATA_DIR/TexturePacks:/sc-server/TexturePacks" \
        -v "$(pwd)/$DATA_DIR/Worlds:/sc-server/Worlds" \
        -v "$(pwd)/$DATA_DIR/ServerSetting.json:/sc-server/ServerSetting.json" \
        -v "$(pwd)/$DATA_DIR/$SC_COMMAND_FIFO_NAME:/sc-server/$SC_COMMAND_FIFO_NAME" \
        -p "28888:28887/udp" \
        "$SC_IMAGE_NAME"
}

# 检查是否存在 DATA_DIR 目录，如果不存在，则初始化
if [ ! -d "$DATA_DIR" ]; then
    if ! init; then
        echo "初始化失败，退出脚本"
        exit 1
    fi
fi

# 拉取镜像
if ! pullImage; then
    echo "镜像拉取失败，退出脚本"
    exit 1
fi

# 检查 Compose 工具是否安装，如果是使用 Compose 启动容器，否则使用 docker 或者 podman 启动容器
if [[ -n $COMPOSE_RUNTIME ]]; then
    echo "已安装 $COMPOSE_RUNTIME，使用 Compose 启动容器"
    cat <<EOF > "$SC_COMPOSE_FILE"
version: '3.8'

services:
  sc-server-compose:
    image: $SC_IMAGE_NAME
    container_name: $SC_CONTAINER_NAME
    volumes:
      - ./$DATA_DIR/Bugs:/sc-server/Bugs
      - ./$DATA_DIR/CharacterSkins:/sc-server/CharacterSkins
      - ./$DATA_DIR/Configs:/sc-server/Configs
      - ./$DATA_DIR/FurniturePacks:/sc-server/FurniturePacks
      - ./$DATA_DIR/NetMods:/sc-server/NetMods
      - ./$DATA_DIR/Plugins:/sc-server/Plugins
      - ./$DATA_DIR/TexturePacks:/sc-server/TexturePacks
      - ./$DATA_DIR/Worlds:/sc-server/Worlds
      - ./$DATA_DIR/ServerSetting.json:/sc-server/ServerSetting.json
      - ./$DATA_DIR/$SC_COMMAND_FIFO_NAME:/sc-server/$SC_COMMAND_FIFO_NAME
    ports:
      - "28888:28887/udp"
EOF
    if $COMPOSE_RUNTIME -f "$SC_COMPOSE_FILE" up -d; then
        echo "容器启动成功"
        echo "使用 $COMPOSE_RUNTIME -f $SC_COMPOSE_FILE down 停止容器"
    else
        echo "容器启动失败"
        exit 1
    fi
else
    echo "未找到 Compose 工具，使用 $CONTAINER_RUNTIME 直接运行容器"
    if runContainerDirectly; then
        echo "容器启动成功"
        echo "使用 $CONTAINER_RUNTIME stop $SC_CONTAINER_NAME 停止容器"
        echo "使用 $CONTAINER_RUNTIME rm $SC_CONTAINER_NAME 移除容器"
    else
        echo "启动容器失败"
        exit 1
    fi
fi
