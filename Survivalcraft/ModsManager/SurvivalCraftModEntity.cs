using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using System.IO;
using System.Reflection;
using System.Text;
using Game.NetWork;
using GameEntitySystem;

namespace Game
{
    public class SurvivalCraftModEntity : ModEntity
    {
        public override bool IsSystemMod => true;
        public SurvivalCraftModEntity()
        {
            List<IContentReader.IContentReader> readers = new List<IContentReader.IContentReader>
            {
                new IContentReader.BitmapFontReader(),
                new IContentReader.DaeModelReader(),
                new IContentReader.ImageReader(),
                new IContentReader.JsonArrayReader(),
                new IContentReader.JsonObjectReader(),
                new IContentReader.JsonModelReader(),
                new IContentReader.MtllibStructReader(),
                new IContentReader.ObjModelReader(),
                new IContentReader.ShaderReader(),
                new IContentReader.SoundBufferReader(),
                new IContentReader.StreamingSourceReader(),
                new IContentReader.StringReader(),
                new IContentReader.SubtextureReader(),
                new IContentReader.Texture2DReader(),
                new IContentReader.XmlReader()
            };
            for (int i = 0; i < readers.Count; i++)
            {
                ContentManager.ReaderList.Add(readers[i].Type, readers[i]);
            }
			MemoryStream memoryStream = new MemoryStream();
			string ContentPath = @"app:/Content.scpak";
			try//检测外置资源是否存在，如果不存在就使用内置资源
			{
				Storage.OpenFile(ContentPath, OpenFileMode.Read).CopyTo(memoryStream);
			}
			catch (Exception)
			{
				Assembly assembly = Assembly.GetExecutingAssembly();
				assembly.GetManifestResourceStream("Game.Content.scpak").CopyTo(memoryStream);
			}
            memoryStream.Position = 0L;
            memoryStream = GetDecipherStream(memoryStream);
            ResourcesMd5 = ModsManager.GetMd5(memoryStream.ToArray());
            ModArchive = ZipArchive.Open(memoryStream, true);
            InitResources();
            LabelWidget.BitmapFont = ContentManager.Get<Engine.Media.BitmapFont>("Fonts/Pericles");
            LoadingScreen.Info("加载资源:" + modInfo?.Name);
        }
        public override void LoadBlocksData()
        {
            LoadingScreen.Info("加载方块数据:" + modInfo?.Name);
            BlocksManager.LoadBlocksData(ContentManager.Get<string>("BlocksData"));
            ContentManager.Dispose("BlocksData");
        }
        public override void LoadDll()
        {
            ModsManager.Dlls.Add(typeof(Program).Assembly.FullName!, typeof(Program).Assembly);
            ModsManager.Dlls.Add(typeof(Project).Assembly.FullName!, typeof(Program).Assembly);
            ModsManager.Dlls.Add(typeof(Matrix).Assembly.FullName!, typeof(Program).Assembly);
            List<Type> BlockTypes = new List<Type>();
            Type[] types = typeof(BlocksManager).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type.IsSubclassOf(typeof(ModLoader)) && !type.IsAbstract)
                {
                    var modLoader = Activator.CreateInstance(types[i]) as ModLoader;
                    modLoader.Entity = this;
                    modLoader.__ModInitialize();
                    Loader = modLoader;
                    ModsManager.ModLoaders.Add(modLoader);
                }
                if (type.IsSubclassOf(typeof(Block)) && !type.IsAbstract)
                {
                    BlockTypes.Add(type);
                }
            }
            for (int i = 0; i < BlockTypes.Count; i++)
            {
                Type type = BlockTypes[i];
                FieldInfo fieldInfo = type.GetRuntimeFields().FirstOrDefault(p => p.Name == "Index" && p.IsPublic && p.IsStatic);
                if (fieldInfo == null || fieldInfo.FieldType != typeof(int))
                {
                    ModsManager.AddException(new InvalidOperationException($"Block type \"{type.FullName}\" does not have static field Index of type int."));
                }
                else
                {
                    int staticIndex = (int)fieldInfo.GetValue(null);
                    var block = (Block)Activator.CreateInstance(type.GetTypeInfo().AsType());
                    block.BlockIndex = staticIndex;
                    Blocks.Add(block);
                }

            }
        }
        public override void LoadXdb(ref XElement xElement)
        {
            LoadingScreen.Info("加载数据库:" + modInfo?.Name);
            xElement = ContentManager.Get<XElement>("Database");
            ContentManager.Dispose("Database");
        }
        public override void LoadCr(ref XElement xElement)
        {
            LoadingScreen.Info("加载合成谱:" + modInfo?.Name);
            xElement = ContentManager.Get<XElement>("CraftingRecipes");
            ContentManager.Dispose("CraftingRecipes");
        }
        public override void LoadClo(ClothingBlock block, ref XElement xElement)
        {
            LoadingScreen.Info("加载衣物数据:" + modInfo?.Name);
            xElement = ContentManager.Get<XElement>("Clothes");
            ContentManager.Dispose("Clothes");
        }
        public override void SaveSettings(XElement xElement)
        {


        }
        public override void LoadSettings(XElement xElement)
        {



        }
        public override void OnBlocksInitalized()
        {
            BlocksManager.AddCategory("Terrain");
            BlocksManager.AddCategory("Plants");
            BlocksManager.AddCategory("Construction");
            BlocksManager.AddCategory("Items");
            BlocksManager.AddCategory("Tools");
            BlocksManager.AddCategory("Weapons");
            BlocksManager.AddCategory("Clothes");
            BlocksManager.AddCategory("Electrics");
            BlocksManager.AddCategory("Food");
            BlocksManager.AddCategory("Spawner Eggs");
            BlocksManager.AddCategory("Painted");
            BlocksManager.AddCategory("Dyed");
            BlocksManager.AddCategory("Fireworks");
        }

        private static MemoryStream GetDecipherStream(Stream stream)
        {
            MemoryStream keepOpenStream = new MemoryStream();
            byte[] buff = new byte[stream.Length];
            stream.Read(buff, 0, buff.Length);
            byte[] hc = Encoding.UTF8.GetBytes("再乱改就跑路，谁也别想玩！");
            bool decipher = true;
            for (int i = 0; i < hc.Length; i++)
            {
                if (hc[i] != buff[i])
                {
                    decipher = false;
                    break;
                }
            }
            if (decipher)
            {
                byte[] buff2 = new byte[buff.Length - hc.Length];
                int k = 0;
                int t = 0;
                int l = (buff2.Length + 1) / 2;
                for (int i = 0; i < buff2.Length; i++)
                {
                    if (i % 2 == 0)
                    {
                        buff2[i] = buff[hc.Length + k];
                        k++;
                    }
                    else
                    {
                        buff2[i] = buff[hc.Length + l + t];
                        t++;
                    }
                }
                keepOpenStream.Write(buff2, 0, buff2.Length);
                keepOpenStream.Flush();
            }
            else
            {
                stream.Position = 0L;
                stream.CopyTo(keepOpenStream);
            }
            stream.Dispose();
            keepOpenStream.Position = 0L;
            return keepOpenStream;
        }
    }
}
