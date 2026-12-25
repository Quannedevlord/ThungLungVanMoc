using UnityEngine;

namespace ThungLungVanMoc.Player
{
    /// <summary>
    /// Single Source of Truth for ALL 5 Active Skills (Ranks 1..5) and ALL 6 Passive Talents (Ranks 1..5).
    /// Read directly by PlayerProgressState, ArenPlayerController, ArenSkillController, and EscMenuHud
    /// so combat formulas and Vietnamese UI descriptions ALWAYS match 100%.
    /// </summary>
    public static class SkillCatalog
    {
        public const float BaseCritDamageMultiplier = 1.32f;
        public const float MaxCombinedDamageReduction = 0.80f;

        public readonly struct ActiveSkillSpec
        {
            public readonly string id;
            public readonly string displayName;
            public readonly string description;
            public readonly int rank;
            public readonly float staminaCost;
            public readonly float cooldown;
            public readonly float damageMultiplier; // per hit (or total for single-hit skills)
            public readonly int hitCount;
            public readonly float radius;
            public readonly float range;
            public readonly float duration;
            public readonly float damageReduction;  // Guard only
            public readonly int pierceCount;        // Sword Wave / Piercing Dash
            public readonly float knockback;

            public ActiveSkillSpec(
                string id, string displayName, string description, int rank,
                float staminaCost, float cooldown, float damageMultiplier, int hitCount,
                float radius, float range, float duration, float damageReduction,
                int pierceCount, float knockback)
            {
                this.id = id;
                this.displayName = displayName;
                this.description = description;
                this.rank = rank;
                this.staminaCost = staminaCost;
                this.cooldown = cooldown;
                this.damageMultiplier = damageMultiplier;
                this.hitCount = hitCount;
                this.radius = radius;
                this.range = range;
                this.duration = duration;
                this.damageReduction = damageReduction;
                this.pierceCount = pierceCount;
                this.knockback = knockback;
            }
        }

        public readonly struct PassiveTalentSpec
        {
            public readonly string id;
            public readonly string displayName;
            public readonly string description;
            public readonly int rank;
            public readonly float atkPercent;
            public readonly float critChanceAdd;
            public readonly float critDamageAdd;
            public readonly float attackSpeedPercent;
            public readonly float moveSpeedPercent;
            public readonly float maxStaminaAdd;
            public readonly float staminaRegenAdd;
            public readonly int maxHpAdd;
            public readonly float damageReductionAdd;
            public readonly float lifestealPercent;
            public readonly float hpOrbDropAdd;

            public PassiveTalentSpec(
                string id, string displayName, string description, int rank,
                float atkPercent = 0f, float critChanceAdd = 0f, float critDamageAdd = 0f,
                float attackSpeedPercent = 0f, float moveSpeedPercent = 0f,
                float maxStaminaAdd = 0f, float staminaRegenAdd = 0f,
                int maxHpAdd = 0, float damageReductionAdd = 0f,
                float lifestealPercent = 0f, float hpOrbDropAdd = 0f)
            {
                this.id = id;
                this.displayName = displayName;
                this.description = description;
                this.rank = rank;
                this.atkPercent = atkPercent;
                this.critChanceAdd = critChanceAdd;
                this.critDamageAdd = critDamageAdd;
                this.attackSpeedPercent = attackSpeedPercent;
                this.moveSpeedPercent = moveSpeedPercent;
                this.maxStaminaAdd = maxStaminaAdd;
                this.staminaRegenAdd = staminaRegenAdd;
                this.maxHpAdd = maxHpAdd;
                this.damageReductionAdd = damageReductionAdd;
                this.lifestealPercent = lifestealPercent;
                this.hpOrbDropAdd = hpOrbDropAdd;
            }
        }

        public static ActiveSkillSpec GetActiveSpec(string id, int rank)
        {
            int r = Mathf.Clamp(rank, 0, PlayerProgressState.MaxSkillRank);
            int eff = Mathf.Max(1, r);

            switch (id)
            {
                case "skill_piercing_dash":
                    return new ActiveSkillSpec(
                        id, "Đâm Xuyên",
                        "Lướt nhanh theo hướng trỏ chuột, miễn sát thương thoáng chốc và đâm xuyên mọi kẻ địch trên đường đi.",
                        r,
                        staminaCost: 20f,
                        cooldown: 5.0f - eff * 0.4f,              // 4.6 -> 3.0s
                        damageMultiplier: 1.15f + eff * 0.25f,    // 140% -> 240% ATK
                        hitCount: 1,
                        radius: 0.78f,
                        range: 3.0f + eff * 0.20f,                // 3.2 -> 4.0u
                        duration: 0.18f,
                        damageReduction: 0f,
                        pierceCount: 99,
                        knockback: 4.5f);

                case "skill_whirlwind":
                {
                    int hits = eff >= 4 ? 4 : 3;
                    float perHit = eff >= 4 ? (0.60f + (eff - 4) * 0.08f) : (0.42f + eff * 0.08f);
                    // R1: 3x50%=150%, R2: 3x58%=174%, R3: 3x66%=198%, R4: 4x60%=240%, R5: 4x68%=272%
                    return new ActiveSkillSpec(
                        id, "Chém Xoáy",
                        "Xoay kiếm 360° liên hoàn quanh Aren, đẩy lùi nhẹ kẻ địch bao vây trong khi vẫn có thể dịch chuyển.",
                        r,
                        staminaCost: 24f,
                        cooldown: 6.0f - eff * 0.4f,              // 5.6 -> 4.0s
                        damageMultiplier: perHit,
                        hitCount: hits,
                        radius: 1.55f + eff * 0.08f,              // 1.63 -> 1.95u
                        range: 0f,
                        duration: hits == 4 ? 0.56f : 0.50f,
                        damageReduction: 0f,
                        pierceCount: 99,
                        knockback: 4.2f);
                }

                case "skill_leap_slash":
                    return new ActiveSkillSpec(
                        id, "Nhảy Chém",
                        "Bật nhảy theo cung ngắn về hướng ngắm rồi giáng kiếm mạnh xuống đất tạo sóng chấn động diện rộng.",
                        r,
                        staminaCost: 26f,
                        cooldown: 7.0f - eff * 0.5f,              // 6.5 -> 4.5s
                        damageMultiplier: 1.50f + eff * 0.30f,    // 180% -> 300% ATK
                        hitCount: 1,
                        radius: 1.65f + eff * 0.10f,              // 1.75 -> 2.15u
                        range: 2.40f + eff * 0.15f,               // 2.55 -> 3.15u
                        duration: 0.30f,
                        damageReduction: 0f,
                        pierceCount: 99,
                        knockback: 6.2f);

                case "skill_guard":
                    return new ActiveSkillSpec(
                        id, "Hộ Thể",
                        "Kích hoạt vòng kiếm khí hộ mệnh quanh Aren, giảm mạnh sát thương nhận vào và chống đẩy lùi.",
                        r,
                        staminaCost: 18f,
                        cooldown: 9.2f - eff * 0.7f,              // 8.5 -> 5.7s
                        damageMultiplier: 0f,
                        hitCount: 0,
                        radius: 1.1f,
                        range: 0f,
                        duration: 2.0f + eff * 0.5f,              // 2.5 -> 4.5s
                        damageReduction: 0.28f + eff * 0.07f,     // 35% -> 63% (capped <= 80% combined)
                        pierceCount: 0,
                        knockback: 0f);

                case "skill_sword_wave":
                default:
                    return new ActiveSkillSpec(
                        "skill_sword_wave", "Sóng Kiếm",
                        "Vung kiếm phóng luồng kiếm khí hình trăng lưỡi liềm xuyên qua nhiều kẻ địch theo hướng ngắm.",
                        r,
                        staminaCost: 20f,
                        cooldown: 4.6f - eff * 0.4f,              // 4.2 -> 2.6s
                        damageMultiplier: 1.05f + eff * 0.20f,    // 125% -> 205% ATK
                        hitCount: 1,
                        radius: 0.85f + eff * 0.05f,              // 0.90 -> 1.10u hitbox width
                        range: 5.8f + eff * 0.6f,                 // 6.4 -> 8.8u travel distance
                        duration: 1.25f,
                        damageReduction: 0f,
                        pierceCount: 1 + (eff + 1) / 2,           // 2, 2, 3, 3, 4 targets
                        knockback: 4.0f);
            }
        }

        public static PassiveTalentSpec GetPassiveSpec(string id, int rank)
        {
            int r = Mathf.Clamp(rank, 0, PlayerProgressState.MaxSkillRank);
            switch (id)
            {
                case "talent_strength":
                    return new PassiveTalentSpec(
                        id, "Sức Mạnh",
                        "Rèn luyện kình lực, tăng trực tiếp sát thương cơ bản cho cả đòn đánh thường và 5 kỹ năng chủ động.",
                        r,
                        atkPercent: r * 0.06f);                   // +6%..+30% ATK

                case "talent_precision":
                    return new PassiveTalentSpec(
                        id, "Sắc Bén",
                        "Nhắm chuẩn điểm yếu giúp tăng cả Tỉ Lệ Chí Mạng lẫn Sát Thương Chí Mạng trên mọi đòn đánh.",
                        r,
                        critChanceAdd: r * 0.04f,                 // +4%..+20% Crit Chance
                        critDamageAdd: r * 0.08f);                // +8%..+40% Crit DMG

                case "talent_agility":
                    return new PassiveTalentSpec(
                        id, "Nhanh Nhẹn",
                        "Tăng tốc độ vung kiếm, rút ngắn nhịp hồi đòn đánh thường và tăng nhẹ tốc độ di chuyển.",
                        r,
                        attackSpeedPercent: r * 0.06f,            // +6%..+30% ASPD
                        moveSpeedPercent: r * 0.03f);             // +3%..+15% Move Speed

                case "talent_serenity":
                    return new PassiveTalentSpec(
                        id, "Bình Tâm",
                        "Điều hòa hơi thở giúp mở rộng Stamina Tối Đa và đẩy nhanh tốc độ hồi phục Stamina mỗi giây.",
                        r,
                        maxStaminaAdd: r * 10f,                   // +10..+50 Max Stamina
                        staminaRegenAdd: r * 5f);                 // +5..+25 Stamina/s

                case "talent_fortitude":
                    return new PassiveTalentSpec(
                        id, "Kiên Cường",
                        "Cường hóa sinh lực tối đa và giảm sát thương nhận vào (cộng dồn an toàn cùng Hộ Thể, tối đa 80%).",
                        r,
                        maxHpAdd: r * 15,                         // +15..+75 Max HP
                        damageReductionAdd: r * 0.05f);           // +5%..+25% DR

                case "talent_bloodblade":
                default:
                    return new PassiveTalentSpec(
                        "talent_bloodblade", "Huyết Kiếm",
                        "Hút máu từ sát thương thực gây lên quái/Boss (không tính hình nộm) và tăng tỉ lệ rơi HP Orb.",
                        r,
                        lifestealPercent: r > 0 ? (0.02f + r * 0.02f) : 0f, // 4%..12% lifesteal
                        hpOrbDropAdd: r * 0.04f);                            // +4%..+20% HP Orb drop
            }
        }

        public static string FormatActiveSummary(string id, int rank)
        {
            ActiveSkillSpec cur = GetActiveSpec(id, rank);
            if (rank <= 0)
            {
                ActiveSkillSpec r1 = GetActiveSpec(id, 1);
                return $"Chưa mở khóa (0/5) · Cấp 1: {FormatActiveInline(r1)}";
            }

            string curStr = FormatActiveInline(cur);
            if (rank >= PlayerProgressState.MaxSkillRank)
                return $"{curStr} · Đã đạt Cấp Tối Đa";

            ActiveSkillSpec nxt = GetActiveSpec(id, rank + 1);
            return $"{curStr}  →  Cấp {rank + 1}: {FormatActiveDelta(nxt)}";
        }

        private static string FormatActiveInline(ActiveSkillSpec s)
        {
            return s.id switch
            {
                "skill_piercing_dash" =>
                    $"ST {Mathf.RoundToInt(s.damageMultiplier * 100f)}% ATK · Lướt {s.range:0.0}m · Hồi {s.cooldown:0.0}s · {Mathf.RoundToInt(s.staminaCost)} Stam",
                "skill_whirlwind" =>
                    $"{s.hitCount} đòn × {Mathf.RoundToInt(s.damageMultiplier * 100f)}% ({Mathf.RoundToInt(s.damageMultiplier * s.hitCount * 100f)}% ATK) · R {s.radius:0.0}m · Hồi {s.cooldown:0.0}s · {Mathf.RoundToInt(s.staminaCost)} Stam",
                "skill_leap_slash" =>
                    $"ST {Mathf.RoundToInt(s.damageMultiplier * 100f)}% ATK · Nổ R {s.radius:0.0}m · Hồi {s.cooldown:0.0}s · {Mathf.RoundToInt(s.staminaCost)} Stam",
                "skill_guard" =>
                    $"Giảm ST {Mathf.RoundToInt(s.damageReduction * 100f)}% · Chống đẩy lùi · Duy trì {s.duration:0.0}s · Hồi {s.cooldown:0.0}s · {Mathf.RoundToInt(s.staminaCost)} Stam",
                "skill_sword_wave" =>
                    $"ST {Mathf.RoundToInt(s.damageMultiplier * 100f)}% ATK · Xuyên {s.pierceCount} địch · Tầm {s.range:0.0}m · Hồi {s.cooldown:0.0}s · {Mathf.RoundToInt(s.staminaCost)} Stam",
                _ => string.Empty
            };
        }

        private static string FormatActiveDelta(ActiveSkillSpec nxt)
        {
            return nxt.id switch
            {
                "skill_piercing_dash" => $"{Mathf.RoundToInt(nxt.damageMultiplier * 100f)}% ATK, Hồi {nxt.cooldown:0.0}s",
                "skill_whirlwind" => $"{nxt.hitCount}×{Mathf.RoundToInt(nxt.damageMultiplier * 100f)}% ATK, Hồi {nxt.cooldown:0.0}s",
                "skill_leap_slash" => $"{Mathf.RoundToInt(nxt.damageMultiplier * 100f)}% ATK, R {nxt.radius:0.0}m, Hồi {nxt.cooldown:0.0}s",
                "skill_guard" => $"Giảm {Mathf.RoundToInt(nxt.damageReduction * 100f)}%, {nxt.duration:0.0}s, Hồi {nxt.cooldown:0.0}s",
                "skill_sword_wave" => $"{Mathf.RoundToInt(nxt.damageMultiplier * 100f)}% ATK, Xuyên {nxt.pierceCount}, Hồi {nxt.cooldown:0.0}s",
                _ => string.Empty
            };
        }

        public static string FormatPassiveSummary(string id, int rank, bool isEquipped)
        {
            string eqTag = rank > 0 ? (isEquipped ? "[Đang trang bị] " : "[Chưa trang bị — hãy gắn vào ô TP] ") : "Chưa mở khóa (0/5) · ";
            int dispRank = Mathf.Max(1, rank);
            PassiveTalentSpec cur = GetPassiveSpec(id, dispRank);
            string valStr = FormatPassiveInline(cur);

            if (rank <= 0) return $"{eqTag}Cấp 1: {valStr}";
            if (rank >= PlayerProgressState.MaxSkillRank) return $"{eqTag}{valStr} · Tối Đa";

            PassiveTalentSpec nxt = GetPassiveSpec(id, rank + 1);
            return $"{eqTag}{valStr}  →  Cấp {rank + 1}: {FormatPassiveInline(nxt)}";
        }

        private static string FormatPassiveInline(PassiveTalentSpec p)
        {
            return p.id switch
            {
                "talent_strength" => $"+{Mathf.RoundToInt(p.atkPercent * 100f)}% ATK",
                "talent_precision" => $"+{Mathf.RoundToInt(p.critChanceAdd * 100f)}% Chí mạng & +{Mathf.RoundToInt(p.critDamageAdd * 100f)}% ST Chí mạng",
                "talent_agility" => $"+{Mathf.RoundToInt(p.attackSpeedPercent * 100f)}% Tốc đánh & +{Mathf.RoundToInt(p.moveSpeedPercent * 100f)}% Di chuyển",
                "talent_serenity" => $"+{Mathf.RoundToInt(p.maxStaminaAdd)} Stamina Tối Đa & +{Mathf.RoundToInt(p.staminaRegenAdd)}/s Hồi Stamina",
                "talent_fortitude" => $"+{p.maxHpAdd} HP Tối Đa & +{Mathf.RoundToInt(p.damageReductionAdd * 100f)}% Giảm ST",
                "talent_bloodblade" => $"Hút {Mathf.RoundToInt(p.lifestealPercent * 100f)}% máu khi đánh địch & +{Mathf.RoundToInt(p.hpOrbDropAdd * 100f)}% Rơi HP Orb",
                _ => string.Empty
            };
        }

        /// <summary>
        /// Shared combat damage roll used identically by basic combo attacks and all 5 Active Skills.
        /// Respects ATK, Sức Mạnh, Sắc Bén (Crit Chance + Crit DMG), and skill multiplier.
        /// </summary>
        public static int RollDamage(PlayerProgressState stats, int overrideBaseAtk, float skillMultiplier, out bool isCrit)
        {
            float baseDmg = stats != null
                ? stats.ComputeBaseAttack(overrideBaseAtk)
                : Mathf.Max(1f, overrideBaseAtk > 0 ? overrideBaseAtk : 15f);
            float critChance = stats != null ? stats.TotalCritChance : 0.06f;
            float critMult = stats != null ? stats.TotalCritDamageMultiplier : BaseCritDamageMultiplier;

            isCrit = Random.value < critChance;
            float dmg = baseDmg * Mathf.Max(0.1f, skillMultiplier) * (isCrit ? critMult : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }
    }
}
