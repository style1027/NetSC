using Engine;
using Engine.Serialization;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml.Linq;
using TemplatesDatabase;

namespace Game
{
    public static class DatabaseManager
    {
        public static GameDatabase m_gameDatabase;

        public static Dictionary<string, ValuesDictionary> m_valueDictionaries = new Dictionary<string, ValuesDictionary>();
        public static GameDatabase GameDatabase
        {
            get
            {
                if (m_gameDatabase != null)
                {
                    return m_gameDatabase;
                }
                throw new InvalidOperationException("Database not loaded.");
            }
        }

        public static ICollection<ValuesDictionary> EntitiesValuesDictionaries => m_valueDictionaries.Values;

        public static XElement DatabaseNode = null;

        public static void Initialize()
        {
            DatabaseNode = null;
            m_valueDictionaries.Clear();
        }
        public static void LoadDataBaseFromXml(XElement node)
        {
            m_gameDatabase = new GameDatabase(XmlDatabaseSerializer.LoadDatabase(node));
            foreach (DatabaseObject explicitNestingChild in GameDatabase.Database.Root.GetExplicitNestingChildren(GameDatabase.EntityTemplateType, directChildrenOnly: false))
            {
                var valuesDictionary = new ValuesDictionary();
                valuesDictionary.PopulateFromDatabaseObject(explicitNestingChild);
                m_valueDictionaries.Add(explicitNestingChild.Name, valuesDictionary);
            }
        }

        public static ValuesDictionary FindEntityValuesDictionary(string entityTemplateName, bool throwIfNotFound)
        {
            if (!m_valueDictionaries.TryGetValue(entityTemplateName, out ValuesDictionary value) && throwIfNotFound)
            {
                throw new InvalidOperationException($"EntityTemplate \"{entityTemplateName}\" not found.");
            }
            return value;
        }

        public static ValuesDictionary FindValuesDictionaryForComponent(ValuesDictionary entityVd, Type componentType)
        {
            foreach (ValuesDictionary item in entityVd.Values.OfType<ValuesDictionary>())
            {
                if (item.DatabaseObject.Type == GameDatabase.MemberComponentTemplateType)
                {
                    Type type = TypeCache.FindType(item.GetValue<string>("Class"), skipSystemAssemblies: true, throwIfNotFound: true);
                    if (componentType.GetTypeInfo().IsAssignableFrom(type.GetTypeInfo()))
                    {
                        return item;
                    }
                }
            }

            return null;
        }

        public static Entity CreateEntity(Project project, string entityTemplateName, bool throwIfNotFound)
        {
            ValuesDictionary valuesDictionary = FindEntityValuesDictionary(entityTemplateName, throwIfNotFound);
            if (valuesDictionary == null)
            {
                return null;
            }
            return project.CreateEntity(valuesDictionary);
        }

        public static Entity CreateEntity(Project project, string entityTemplateName, ValuesDictionary overrides, bool throwIfNotFound)
        {
            ValuesDictionary valuesDictionary = FindEntityValuesDictionary(entityTemplateName, throwIfNotFound);
            if (valuesDictionary != null)
            {
                valuesDictionary.ApplyOverrides(overrides);
                return project.CreateEntity(valuesDictionary);
            }
            return null;
        }
        /// <summary>
        /// 检查Database数据是否被修改器修改
        /// </summary>
        public static void CheckDataBaseValid()
        {
            Task.Run(() => {
                var startTime = Time.RealTime;
                var d = new GameDatabase(XmlDatabaseSerializer.LoadDatabase(DatabaseNode));
                var llBase = GetParameterTypeList(GameDatabase);
                var ll = GetParameterTypeList(d);
                var useTime = Time.RealTime - startTime;
                for (int i = 0; i < ll.Count; i++)
                {
                    var a = ll[i]; var b = llBase[i];
                    if (a.Value.ToString() != b.Value.ToString())
                    {
                        Program.RamDataChangeException("Database", a.Name);
                    }
                }
#if DEBUG
                Log.Information($"本次检测Database数据耗时：{useTime:0.000}s");
#endif
            });
        }
        public static List<DatabaseObject> GetParameterTypeList(GameDatabase database)
        {
            var playerEntityGuid = new Guid("4be6c1c5-d65d-4537-8a8b-a391969e6dc2");//玩家的EntityTemplate的Guid
            var djBase = database.Database.FindDatabaseObject(playerEntityGuid, database.EntityTemplateType, true);
            var pp = djBase.GetExplicitNestingChildren(database.MemberComponentTemplateType, true);
            List<DatabaseObject> Parameters = new List<DatabaseObject>();
            foreach (var pa in pp)
            {
                var ll = pa.GetExplicitNestingChildren(database.ParameterType, true);
                foreach (var la in ll) Parameters.Add(la);
            }
            return Parameters;
        }
    }
}
