public static class StatText
{
    public static string Title(Language language, int index)
    {
        switch (index)
        {
            case 0: return Localization.T(language, "Урон", "Damage", "Kerusakan");
            case 1: return Localization.T(language, "Шанс попадания", "Hit chance", "Peluang kena");
            case 2: return Localization.T(language, "Дальность", "Range", "Jarak");
            case 3: return Localization.T(language, "Патроны", "Ammo", "Amunisi");
            case 4: return Localization.T(language, "Сила", "Strength", "Kekuatan");
            case 5: return Localization.T(language, "Удары", "Blunt", "Pukulan");
            case 6: return Localization.T(language, "Пули", "Bullets", "Peluru");
            case 7: return Localization.T(language, "Взрывы", "Explosions", "Ledakan");
            case 8: return Localization.T(language, "Огонь", "Fire", "Api");
            case 9: return Localization.T(language, "Радиация", "Radiation", "Radiasi");
            default: return "";
        }
    }

    public static string Body(Language language, int index)
    {
        switch (index)
        {
            case 0:
                return Localization.T(language,
                    "Сколько здоровья снимет одно попадание. Число выбирается случайно от меньшего к большему. Значок — тип урона: удар, пуля, взрыв, огонь или радиация. Броня снижает только урон своего типа.",
                    "How much health one hit removes. The number is picked at random between the lower and the higher value. The icon is the damage type: blunt, bullet, explosion, fire, or radiation. Armor only reduces damage of its own type.",
                    "Berapa banyak kesehatan yang hilang dalam satu serangan. Angkanya dipilih acak antara nilai kecil dan besar. Ikon menunjukkan jenis kerusakan: pukulan, peluru, ledakan, api, atau radiasi. Armor hanya mengurangi kerusakan dari jenis yang sama.");
            case 1:
                return Localization.T(language,
                    "Вероятность попасть по цели. Растёт от навыка этого оружия. Если силы меньше, чем нужно оружию, каждый недостающий пункт силы отнимает 20%.",
                    "The chance to hit the target. It grows with the skill for this weapon. If your strength is below what the weapon needs, each missing point of strength takes away 20%.",
                    "Peluang mengenai target. Naik bersama keterampilan senjata ini. Jika kekuatan di bawah kebutuhan senjata, setiap poin yang kurang mengurangi 20%.");
            case 2:
                return Localization.T(language,
                    "Дистанция атаки. Цель дальше этого расстояния ударить нельзя.",
                    "Attack distance. A target beyond this range cannot be hit.",
                    "Jarak serangan. Target yang lebih jauh dari jarak ini tidak bisa terkena.");
            case 3:
                return Localization.T(language,
                    "Сколько подходящих патронов лежит в инвентаре. Значок показывает их тип. У кулаков и холодного оружия ячейка пустая: патроны не нужны.",
                    "How many matching rounds are in the inventory. The icon shows their type. Fists and melee weapons leave this empty: they need no ammo.",
                    "Berapa banyak peluru yang cocok ada di inventaris. Ikon menunjukkan jenisnya. Tinju dan senjata jarak dekat mengosongkan kotak ini: amunisi tidak diperlukan.");
            case 4:
                return Localization.T(language,
                    "Сколько силы требует оружие. Зелёное число — силы хватает. Красное — не хватает, и из-за этого падает шанс попадания. Без оружия здесь показана ваша сила.",
                    "How much strength the weapon requires. Green means you have enough. Red means you do not, and the chance to hit drops because of it. With no weapon equipped, this shows your strength.",
                    "Berapa banyak kekuatan yang dibutuhkan senjata. Angka hijau berarti kekuatan cukup. Angka merah berarti kurang, dan peluang kena ikut turun. Tanpa senjata, di sini terlihat kekuatan Anda.");
            case 5:
                return Localization.T(language,
                    "Процент дробящего урона, который вы блокируете: кулаки и холодное оружие. В число уже входят броня и бонусы перков.",
                    "The percent of blunt damage you block: fists and melee weapons. The number already includes armor and perk bonuses.",
                    "Persen kerusakan tumbukan yang Anda tahan: tinju dan senjata jarak dekat. Angka ini sudah termasuk armor dan bonus perk.");
            case 6:
                return Localization.T(language,
                    "Процент урона от пуль, который вы блокируете. В число уже входят броня и бонусы перков.",
                    "The percent of bullet damage you block. The number already includes armor and perk bonuses.",
                    "Persen kerusakan peluru yang Anda tahan. Angka ini sudah termasuk armor dan bonus perk.");
            case 7:
                return Localization.T(language,
                    "Процент урона от гранат и взрывов, который вы блокируете. В число уже входят броня и бонусы перков.",
                    "The percent of grenade and explosion damage you block. The number already includes armor and perk bonuses.",
                    "Persen kerusakan granat dan ledakan yang Anda tahan. Angka ini sudah termasuk armor dan bonus perk.");
            case 8:
                return Localization.T(language,
                    "Процент огненного урона, который вы блокируете. В число уже входят броня и бонусы перков.",
                    "The percent of fire damage you block. The number already includes armor and perk bonuses.",
                    "Persen kerusakan api yang Anda tahan. Angka ini sudah termasuk armor dan bonus perk.");
            case 9:
                return Localization.T(language,
                    "Какая доля радиации не проходит. Чем выше процент, тем медленнее растёт облучение. В число уже входят броня и бонусы перков.",
                    "How much of the radiation is stopped. The higher the percent, the slower the exposure builds. The number already includes armor and perk bonuses.",
                    "Persen radiasi yang tidak menembus perlindungan. Semakin tinggi angkanya, semakin lambat radiasi menumpuk. Angka ini sudah termasuk armor dan bonus perk.");
            default:
                return "";
        }
    }
}
