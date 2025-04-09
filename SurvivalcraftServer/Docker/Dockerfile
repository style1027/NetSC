FROM  registry.cn-hangzhou.aliyuncs.com/yunus4832/dotnet-runtime:9.0
COPY ./sc-server /sc-server
WORKDIR /sc-server

EXPOSE 28887

ENTRYPOINT [ "dotnet", "./Survivalcraft.dll" ]

