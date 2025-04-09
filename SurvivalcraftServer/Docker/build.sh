#!/bin/bash

IMAGE_NAME="registry.cn-hangzhou.aliyuncs.com/yunus4832/sc-server"
TAG="2.4.0"

CONTAINER_NAME="sc-server"

# 检查容器是否正在运行，如果是，则停止它
 if podman ps --filter "name=${CONTAINER_NAME}" --format "{{.Names}}" | grep -q "${CONTAINER_NAME}"; then
     echo "Stopping running container: ${CONTAINER_NAME}"
     podman stop "${CONTAINER_NAME}"
 fi

 # 检查容器是否存在，如果存在，则删除它
 if podman ps -a --filter "name=${CONTAINER_NAME}" --format "{{.Names}}" | grep -q "${CONTAINER_NAME}"; then
     echo "Removing existing container: ${CONTAINER_NAME}"
     podman rm "${CONTAINER_NAME}"
 fi

# 检查镜像是否存在，如果存在，则删除它
if podman images --filter "reference=${IMAGE_NAME}:${TAG}" --format "{{.Repository}}:{{.Tag}}" | grep -q "${IMAGE_NAME}:${TAG}"; then
    echo "Removing existing image: ${IMAGE_NAME}:${TAG}"
    podman rmi "${IMAGE_NAME}:${TAG}"
fi

 # 构建 Docker 镜像
 echo "Building new image: ${IMAGE_NAME}:${TAG}"
 podman build --tag "${IMAGE_NAME}:${TAG}" -f ./Dockerfile
