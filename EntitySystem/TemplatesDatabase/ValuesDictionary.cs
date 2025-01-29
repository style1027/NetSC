using Engine.Serialization;
using MessagePack;
using MessagePack.Resolvers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using XmlUtilities;
using System.Runtime.Remoting.Contexts;
using Engine;
using System.ComponentModel;
using System.Reflection;

namespace TemplatesDatabase
{
    public class ValuesDictionary : IEnumerable<KeyValuePair<string, object>>, IEnumerable
    {
        private Dictionary<string, object> m_dictionary = new Dictionary<string, object>();

        private DatabaseObject m_databaseObject;

        public int Count => m_dictionary.Count;

        public IEnumerable<string> Keys => m_dictionary.Keys;

        public IEnumerable<object> Values => m_dictionary.Values;

        public DatabaseObject DatabaseObject
        {
            get
            {
                return m_databaseObject;
            }
            set
            {
                m_databaseObject = value;
            }
        }

        public object this[string key]
        {
            get
            {
                return GetValue<object>(key);
            }
            set
            {
                SetValue(key, value);
            }
        }

        public bool ContainsKey(string key)
        {
            return m_dictionary.ContainsKey(key);
        }

        public T GetValue<T>(string key)
        {
            if (m_dictionary.TryGetValue(key, out object value))
            {
                return (T)value;
            }
            throw new InvalidOperationException($"Required value \"{key}\" not found in values dictionary");
        }

        public T GetValue<T>(string key, T defaultValue)
        {
            if (m_dictionary.TryGetValue(key, out object value))
            {
                return (T)value;
            }
            return defaultValue;
        }

        public void SetValue<T>(string key, T value)
        {
            m_dictionary[key] = value;
        }

        public void Add<T>(string key, T value)
        {
            m_dictionary.Add(key, value);
        }

        public void Clear()
        {
            m_dictionary.Clear();
        }

        public void Save(XElement node)
        {
            foreach (KeyValuePair<string, object> item in m_dictionary)
            {
                ValuesDictionary valuesDictionary = item.Value as ValuesDictionary;
                if (valuesDictionary != null)
                {
                    XElement node2 = XmlUtils.AddElement(node, "Values");
                    XmlUtils.SetAttributeValue(node2, "Name", item.Key);
                    valuesDictionary.Save(node2);
                }
                else
                {
                    XElement node3 = XmlUtils.AddElement(node, "Value");
                    XmlUtils.SetAttributeValue(node3, "Name", item.Key);
                    XmlUtils.SetAttributeValue(node3, "Type", TypeCache.GetShortTypeName(item.Value.GetType().FullName));
                    XmlUtils.SetAttributeValue(node3, "Value", item.Value);
                }
            }
        }

        public void PopulateFromDatabaseObject(DatabaseObject databaseObject)
        {
            m_databaseObject = databaseObject;
            foreach (DatabaseObject effectiveNestingChild in databaseObject.GetEffectiveNestingChildren(null, directChildrenOnly: true))
            {
                if (effectiveNestingChild.Type.SupportsValue)
                {
                    if (effectiveNestingChild.Value is ProceduralValue)
                    {
                        object value = ((ProceduralValue)effectiveNestingChild.Value).Parse(databaseObject);
                        SetValue(effectiveNestingChild.Name, value);
                    }
                    else
                    {
                        SetValue(effectiveNestingChild.Name, effectiveNestingChild.Value);
                    }
                }
                else
                {
                    ValuesDictionary valuesDictionary = new ValuesDictionary();
                    valuesDictionary.PopulateFromDatabaseObject(effectiveNestingChild);
                    SetValue(effectiveNestingChild.Name, valuesDictionary);
                }
            }
        }

        public void ApplyOverrides(ValuesDictionary overridesValuesDictionary)
        {
            foreach (KeyValuePair<string, object> item in overridesValuesDictionary)
            {
                ValuesDictionary valuesDictionary = item.Value as ValuesDictionary;
                if (valuesDictionary != null)
                {
                    ValuesDictionary valuesDictionary2 = GetValue<object>(item.Key, null) as ValuesDictionary;
                    if (valuesDictionary2 == null)
                    {
                        valuesDictionary2 = new ValuesDictionary();
                        SetValue(item.Key, valuesDictionary2);
                    }
                    valuesDictionary2.ApplyOverrides(valuesDictionary);
                }
                else
                {
                    SetValue(item.Key, item.Value);
                }
            }
        }

        public void ApplyOverrides(XElement overridesNode)
        {
            foreach (XElement item in overridesNode.Elements())
            {
                if (item.Name == "Value")
                {
                    string attributeValue = XmlUtils.GetAttributeValue<string>(item, "Name");
                    string attributeValue2 = XmlUtils.GetAttributeValue<string>(item, "Type", null);
                    Type type;
                    if (attributeValue2 == null)
                    {
                        object value = GetValue<object>(attributeValue, null);
                        if (value == null)
                        {
                            throw new InvalidOperationException($"Type of override \"{attributeValue}\" cannot be determined.");
                        }
                        type = value.GetType();
                    }
                    else
                    {
                        type = TypeCache.FindType(attributeValue2, skipSystemAssemblies: false, throwIfNotFound: true);
                    }
                    object attributeValue3 = XmlUtils.GetAttributeValue(item, "Value", type);
                    SetValue(attributeValue, attributeValue3);
                }
                else
                {
                    if (!(item.Name == "Values"))
                    {
                        throw new InvalidOperationException($"Unrecognized element \"{item.Name}\" in values dictionary overrides XML.");
                    }
                    string attributeValue4 = XmlUtils.GetAttributeValue<string>(item, "Name");
                    ValuesDictionary valuesDictionary = GetValue<object>(attributeValue4, null) as ValuesDictionary;
                    if (valuesDictionary == null)
                    {
                        valuesDictionary = new ValuesDictionary();
                        SetValue(attributeValue4, valuesDictionary);
                    }
                    valuesDictionary.ApplyOverrides(item);
                }
            }
        }

        public void ApplyOverridesUseMessagePack(byte[] messagePackData)
        {
            // var json = MessagePackSerializer.ConvertToJson(messagePackData);
            // Console.WriteLine(json);
            var dynamicModel = MessagePackSerializer.Deserialize<IDictionary<object, object>>(messagePackData, ContractlessStandardResolver.Options);
            try
            {
                ApplyOverridesUseDictionary(dynamicModel);
            }
            catch (Exception ex)
            {
                throw new Exception("IDictionary to ValuesDictionary  error :" + ex.Message);
            }
        }

        private void ApplyOverridesUseDictionary(IDictionary<object, object> dictionary)
        {
            foreach (var keyValue in dictionary)
            {
                if (keyValue.Value is object[] objs)
                {
                    string keyName = keyValue.Key.ToString();
                    string keyType = objs[0].ToString();
                    Type type;
                    if (keyType == null)
                    {
                        object value = GetValue<object>(keyName, null);
                        if (value == null)
                        {
                            throw new InvalidOperationException($"Type of override \"{keyName}\" cannot be determined.");
                        }
                        type = value.GetType();
                    }
                    else
                    {
                        type = TypeCache.FindType(keyType, skipSystemAssemblies: false, throwIfNotFound: true);
                    }
                    if (type == typeof(bool) || type.IsPrimitive || type == typeof(string))
                    {
                        object value = Convert.ChangeType(objs[1], type);

                        // Console.WriteLine($"{keyName}:{objs[1].GetType()}<=>{value.GetType()} : {objs[1]}<=>{value}");
                        SetValue(keyName, value);
                        //Console.WriteLine("set value ok");
                        // SetValue(keyName, Convert.ChangeType(objs[1], type));
                    }
                    else
                    {
                        string theData = objs[1].ToString();
                        // Console.WriteLine("str: "+ theData);
                        object theValue = HumanReadableConverter.ConvertFromString(type, theData);
                        // Console.WriteLine($"{theValue.GetType()} => {theValue}");
                        SetValue(keyName, theValue);
                    }
                }
                else if (keyValue.Value is IDictionary<object, object> subDic)
                {
                    string value2 = keyValue.Key.ToString();
                    ValuesDictionary valuesDictionary = GetValue<object>(value2, null) as ValuesDictionary;
                    if (valuesDictionary == null)
                    {
                        valuesDictionary = new ValuesDictionary();
                        SetValue(value2, valuesDictionary);
                    }
                    valuesDictionary.ApplyOverridesUseDictionary(subDic);
                }
            }
        }

        public string ToJsonText()
        {
            var jsonText = MessagePackSerializer.ConvertToJson(ToMessagePack());
            return jsonText;
        }

        public void ApplyOverridesUseJson(string jsonText, out byte[] data)
        {
            jsonText = jsonText.Replace("Infinity", "999999999");
            data = MessagePackSerializer.ConvertFromJson(jsonText);
            ApplyOverridesUseMessagePack(data);
        }

        public byte[] ToMessagePack()
        {
            Dictionary<object, object> dic = new Dictionary<object, object>();
            SaveToDictionary(dic);
            // byte[] bytes = MessagePackSerializer.Serialize(dic);
            // var json = MessagePackSerializer.ConvertToJson(bytes);
            // Console.WriteLine(json);

            return MessagePackSerializer.Serialize(dic);
        }

        public void SaveToDictionary(IDictionary<object, object> dictionary)
        {
            foreach (KeyValuePair<string, object> item in m_dictionary)
            {
                ValuesDictionary valuesDictionary = item.Value as ValuesDictionary;
                if (valuesDictionary != null)
                {
                    Dictionary<object, object> subDic = new Dictionary<object, object>();
                    dictionary[item.Key] = subDic;
                    valuesDictionary.SaveToDictionary(subDic);
                }
                else
                {
                    if (item.Value.GetType() == typeof(bool) || item.Value.GetType().IsPrimitive || item.Value.GetType() == typeof(string))
                    {
                        dictionary[item.Key] = new object[2] { TypeCache.GetShortTypeName(item.Value.GetType().FullName), item.Value };
                    }
                    else
                    {
                        dictionary[item.Key] = new object[2] { TypeCache.GetShortTypeName(item.Value.GetType().FullName), HumanReadableConverter.ConvertToString(item.Value) };
                    }
                }
            }
        }

        public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
        {
            return m_dictionary.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return m_dictionary.GetEnumerator();
        }
    }
}
