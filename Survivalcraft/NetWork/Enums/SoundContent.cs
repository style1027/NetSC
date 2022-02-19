using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LiteNetLib.Utils;
using GameEntitySystem;
using Engine;

namespace Game.NetWork
{
    public enum SoundContent : byte
    {
        CreatureAttackSound,
        ExplosionWithSound,
		ExplosionWithoutSound,
		PickupItemSound,
		CollectExperienceSound,
		BowSound,
		CrossbowShootSound,
		CrossbowBoingSound,
		MusketFireSound,
		MusketMisfireSound,
		ThrowSound,
		DigBlockSound,
		BurnAwaySound
    }

    public static class SoundContentHelper
    {
		private static Random random = new Random();

		public static void SendCreatureAttackSound(ComponentCreatureSounds sounds)
		{
			if (CommonLib.WorkType != WorkType.Server) return;
			CommonLib.Net.SendPackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)SoundContent.CreatureAttackSound);
				w.Put(sounds.m_componentCreature.ComponentBody.CreatureID);
			});
        }

		public static void SendExplosionSound(Vector3 position, float num2, float delay, bool playExplosionSound)
		{
			if (CommonLib.WorkType != WorkType.Server) return;
			CommonLib.Net.SendPackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)(playExplosionSound ? SoundContent.ExplosionWithSound : SoundContent.ExplosionWithoutSound));
				w.PutVector3(position);
				w.Put(num2);
				w.Put(delay);
			});
		}

		public static void SendPickupItemSound(Vector3 position)
		{
			if (CommonLib.WorkType != WorkType.Server) return;
			CommonLib.Net.SendPackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)SoundContent.PickupItemSound);
				w.PutVector3(position);
			});
		}

		public static void SendAimSound(SoundContent content, ComponentMiner miner, Vector3 position)
		{
			if (CommonLib.WorkType != WorkType.Server) return;
			var package = CommonLib.Net.MakePackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)content);
				w.Put(miner.ComponentCreature.ComponentBody.CreatureID);
			});
			var guid = miner.ComponentPlayer?.PlayerData.PlayerGUID;
			CommonLib.Net.SendToAllExcept(package, CommonLib.Net.GetClientByGUID(guid));
        }

		public static void SendDigBlockSound(ComponentMiner miner, int value, Point3 position)
		{
			if (CommonLib.WorkType != WorkType.Server) return;
			byte? cid = miner.ComponentPlayer?.PlayerData.ClientId;
			var package = CommonLib.Net.MakePackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)SoundContent.DigBlockSound);
				w.Put(value);
				w.PutTerrainPoint3(position);
			});
			CommonLib.Net.SendToAllExcept(package, cid);
		}

		public static void SendBurnAwaySound(Point3 position)
        {
			if (CommonLib.WorkType != WorkType.Server) return;
			CommonLib.Net.SendPackage(PackageFlag.Sound, w =>
			{
				w.Put((byte)SoundContent.BurnAwaySound);
				w.PutTerrainPoint3(position);
			});
		}

		public static void PlaySoundContent(SoundContent content, NetDataReader r, Project project)
        {
			var audio = project.FindSubsystem<SubsystemAudio>();
			var noise = project.FindSubsystem<SubsystemNoise>();
			switch (content)
            {
                case SoundContent.CreatureAttackSound:
                    project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreatureSounds>()?.PlayAttackSound();
                    break;
                case SoundContent.ExplosionWithSound:
					PlayExplosion(audio, noise, r.GetVector3(), r.GetFloat(), r.GetFloat(), true);
					break;
				case SoundContent.ExplosionWithoutSound:
					PlayExplosion(audio, noise, r.GetVector3(), r.GetFloat(), r.GetFloat(), false);
					break;
				case SoundContent.PickupItemSound:
					audio.PlaySound("Audio/PickableCollected", 0.7f, -0.4f, r.GetVector3(), 2f, autoDelay: false);
					break;
				case SoundContent.CollectExperienceSound:
					audio.PlaySound("Audio/ExperienceCollected", 0.2f, random.Float(-0.1f, 0.4f), 0f, 0f);
					break;
				case SoundContent.BowSound:
                    {
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
                        {
							Vector3 vector = cc.ComponentCreatureModel.EyePosition + cc.ComponentBody.Matrix.Right * 0.3f - cc.ComponentBody.Matrix.Up * 0.2f;
							audio.PlaySound("Audio/Bow", 1f, random.Float(-0.1f, 0.1f), vector, 3f, autoDelay: true);
						}
						break;
					}
				case SoundContent.CrossbowShootSound:
					{
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
						{
							audio.PlaySound("Audio/Bow", 1f, random.Float(-0.1f, 0.1f), cc.ComponentCreatureModel.EyePosition, 3f, 0.05f);
						}
						break;
					}
				case SoundContent.CrossbowBoingSound:
					{
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
						{
							audio.PlaySound("Audio/CrossbowBoing", 1f, random.Float(-0.1f, 0.1f), cc.ComponentCreatureModel.EyePosition, 3f, 0f);
						}
						break;
					}
				case SoundContent.MusketFireSound:
					{
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
						{
							Vector3 vector2 = cc.ComponentCreatureModel.EyePosition + cc.ComponentBody.Matrix.Right * 0.3f - cc.ComponentBody.Matrix.Up * 0.2f;
							audio.PlaySound("Audio/MusketFire", 1f, random.Float(-0.1f, 0.1f), cc.ComponentCreatureModel.EyePosition, 10f, autoDelay: true);
							noise.MakeNoise(vector2, 1f, 40f);
						}
						break;
					}
				case SoundContent.MusketMisfireSound:
					{
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
						{
							audio.PlaySound("Audio/MusketMisfire", 1f, random.Float(-0.1f, 0.1f), cc.ComponentCreatureModel.EyePosition, 3f, autoDelay: true);
						}
						break;
					}
				case SoundContent.ThrowSound:
					{
						var cc = project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(r.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (cc != null)
						{
							audio.PlaySound("Audio/Throw", random.Float(0.2f, 0.3f), random.Float(-0.2f, 0.2f), cc.ComponentCreatureModel.EyePosition, 2f, autoDelay: true);
						}
						break;
					}
				case SoundContent.DigBlockSound:
                    {
						project.FindSubsystem<SubsystemSoundMaterials>().PlayImpactSound(r.GetInt(), new Vector3(r.GetTerrainPoint3()), 2f);
						break;
                    }
				case SoundContent.BurnAwaySound:
					{
						var point = r.GetTerrainPoint3();
						var terrain = project.FindSubsystem<SubsystemTerrain>();
						project.FindSubsystem<SubsystemParticles>().AddParticleSystem(new BurntDebrisParticleSystem(terrain, point.X, point.Y, point.Z));
						audio.PlayRandomSound("Audio/Sizzles", 1f, random.Float(-0.25f, 0.25f), new Vector3(point), 3f, autoDelay: true);
						break;
					}
			}
        }

        public static void PlayExplosion(SubsystemAudio audio, SubsystemNoise noise, Vector3 position, float num2, float delay, bool playExplosionSound)
        {
			var random = SubsystemExplosions.m_random;
			if (num2 > 1000000f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionEnormous", 1f, random.Float(-0.1f, 0.1f), position, 40f, delay);
				}
				noise.MakeNoise(position, 1f, 100f);
			}
			else if (num2 > 100000f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionHuge", 1f, random.Float(-0.2f, 0.2f), position, 30f, delay);
				}
				noise.MakeNoise(position, 1f, 70f);
			}
			else if (num2 > 20000f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionLarge", 1f, random.Float(-0.2f, 0.2f), position, 26f, delay);
				}
				noise.MakeNoise(position, 1f, 50f);
			}
			else if (num2 > 4000f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionMedium", 1f, random.Float(-0.2f, 0.2f), position, 24f, delay);
				}
				noise.MakeNoise(position, 1f, 40f);
			}
			else if (num2 > 100f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionSmall", 1f, random.Float(-0.2f, 0.2f), position, 22f, delay);
				}
				noise.MakeNoise(position, 1f, 35f);
			}
			else if (num2 > 0f)
			{
				if (playExplosionSound)
				{
					audio.PlaySound("Audio/ExplosionTiny", 1f, random.Float(-0.2f, 0.2f), position, 20f, delay);
				}
				noise.MakeNoise(position, 1f, 30f);
			}
		}
    }
}
