using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public class PlayerStats
    {
        public float maxHP = 100f;
        public float moveSpeed = 6f;
        public float damage = 10f;
        public float fireRate = 3.5f;
        public float projectileSpeed = 17f;
        public float projectileSize = 0.35f;
        public int projectiles = 1;
        public int pierce;
        public float critChance = 0.05f;
        public float critMultiplier = 2f;
        public float pickupRadius = 2.5f;
        public float regen;
        public float dashCooldown = 1.4f;
        public bool sanctuary;
    }

    public class Upgrade
    {
        public string title;
        public string description;
        public int maxStacks;
        public int stacks;
        public Color color;
        public Action<GameManager> apply;

        public bool Available => stacks < maxStacks;
    }

    public static class UpgradeCatalog
    {
        static readonly Color Offense = new Color(1f, 0.55f, 0.3f);
        static readonly Color Defense = new Color(0.45f, 0.85f, 0.5f);
        static readonly Color Light = new Color(1f, 0.85f, 0.4f);
        static readonly Color Arcane = new Color(0.55f, 0.75f, 1f);

        public static List<Upgrade> Create() => new List<Upgrade>
        {
            New("Тайная сила", "+25% к урону снарядов.", 6, Offense, g => g.stats.damage *= 1.25f),
            New("Быстрые руки", "+20% к скорости стрельбы.", 6, Offense, g => g.stats.fireRate *= 1.2f),
            New("Расщепление", "+1 снаряд за выстрел.", 4, Arcane, g => g.stats.projectiles += 1),
            New("Пронзающий свет", "Снаряды пробивают ещё 1 врага.", 3, Arcane, g => g.stats.pierce += 1),
            New("Зоркий глаз", "+8% к шансу критического удара.", 5, Offense, g => g.stats.critChance += 0.08f),
            New("Пылающие снаряды", "+25% к скорости и +20% к размеру снарядов.", 3, Arcane, g =>
            {
                g.stats.projectileSpeed *= 1.25f;
                g.stats.projectileSize *= 1.2f;
            }),
            New("Быстрые сапоги", "+12% к скорости бега, рывок восстанавливается быстрее.", 4, Defense, g =>
            {
                g.stats.moveSpeed *= 1.12f;
                g.stats.dashCooldown *= 0.85f;
            }),
            New("Железное сердце", "+25 к максимальному здоровью и лечение на 25.", 5, Defense, g =>
            {
                g.stats.maxHP += 25f;
                if (PlayerController.Instance) PlayerController.Instance.Heal(25f);
            }),
            New("Второе дыхание", "Восстановление 1 здоровья в секунду.", 3, Defense, g => g.stats.regen += 1f),
            New("Магнит душ", "+40% к радиусу сбора душ.", 3, Defense, g => g.stats.pickupRadius *= 1.4f),
            New("Оберег фонаря", "+60 к прочности фонаря и ремонт на 60.", 5, Light, g =>
            {
                if (!Lantern.Instance) return;
                Lantern.Instance.maxHP += 60f;
                Lantern.Instance.Heal(60f);
            }),
            New("Святилище", "В свете фонаря: на 25% меньше урона и на 15% быстрее стрельба.", 1, Light, g => g.stats.sanctuary = true),
        };

        static Upgrade New(string title, string description, int max, Color color, Action<GameManager> apply) =>
            new Upgrade { title = title, description = description, maxStacks = max, color = color, apply = apply };
    }
}
