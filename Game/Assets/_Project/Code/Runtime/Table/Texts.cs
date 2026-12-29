using System;
using System.Text.RegularExpressions;
using Game.Core;
using Unity.Scripting.LifecycleManagement;

namespace Game.Runtime
{
    public enum Language
    {
        English,
        Turkish
    }

    /// <summary>
    /// Every word the player reads, in both languages. The numbers come from the rules, so a text can never promise
    /// something else. In Turkish no number gets an ending, because the ending would change with the number.
    /// </summary>
    [NoAutoStaticsCleanup] // every start sets it again
    internal static class Texts
    {
        /// <summary>Texts that are already shown do not change with it.</summary>
        public static Language Language { get; set; }

        /// <summary>The same in every language, so that everybody finds the own one.</summary>
        public static string OwnName(Language language) => language switch
        {
            Language.English => "English",
            Language.Turkish => "Türkçe",
            _ => throw new ArgumentOutOfRangeException(nameof(language), language, null)
        };

        public static string Skips => In("Skips this turn", "Bu eli pas geçiyor");
        public static string NothingHappens => In("Nothing happens.", "Boşa gitti.");
        public static string GoOn => In("Tap to go on", "Devam için dokun");

        public static string Won => In("You won!", "Kazandın!");
        public static string FightNow => In("Fight!", "Dövüş!");
        public static string Done => In("Done", "Tamam");
        public static string TapToSee => In("Tap to see what it does.", "Ne işe yaradığını görmek için dokun.");
        public static string Sold => In("Sold!", "Satıldı!");
        public static string Yours => In("Yours", "Seninkiler");
        public static string InTheNextFight => In("In the next fight", "Sonraki dövüşte");
        public static string InTheBag => In("In the bag", "Çantada");
        public static string NothingYet => In("Nothing yet", "Henüz bir şey yok");
        public static string YourSkills => In("Your skills", "Yeteneklerin");
        public static string YourItems => In("Your items", "Eşyaların");
        public static string OnlySlotsWork => In("Only what is in a slot works in a fight. Tap something twice to move it.", "Dövüşte yalnızca yukarıdakiler işe yarar. Takıp çıkarmak için iki kez dokun.");
        public static string TakeAlong => In("Take along", "Tak");
        public static string PutAway => In("Put away", "Çıkar");
        public static string Swap => In("Swap", "Değiştir");
        public static string Cancel => In("Cancel", "Vazgeç");
        public static string WhichGoesOut => In("Tap the one above that goes out.", "Yukarıda hangisi çıkacaksa ona dokun.");
        public static string New => In("New!", "Yeni!");
        public static string Again => In("Again!", "Tekrar!");
        public static string AnotherHero => In("Another hero", "Başka kahraman");
        public static string LongestRunEver => In("Longest run!", "En uzun tur!");

        public static string Settings => In("Settings", "Ayarlar");
        public static string Sound => In("Sound", "Ses");
        public static string Vibration => In("Vibration", "Titreşim");
        public static string Licences => In("Licences", "Lisanslar");
        public static string Credits => In("Credits", "Emeği Geçenler");
        public static string GiveUp => In("Give up", "Turu bırak");
        public static string GiveUpQuestion => In("Give up this run?", "Turu bırakıyor musun?");
        public static string GiveUpMeans => In("It ends here. The next one starts with the first enemy.", "Tur burada biter. Sonraki tur ilk düşmandan başlar.");
        public static string KeepPlaying => In("Keep playing", "Oynamaya devam");
        public static string Back => In("Back", "Geri");
        public static string CreditsText => In(
            "Game, ideas and decisions\nMuhammed Can Yalçın\n\nFont\nBaloo 2 by The Baloo 2 Project Authors",
            "Oyun, fikirler ve kararlar\nMuhammed Can Yalçın\n\nYazı tipi\nBaloo 2, The Baloo 2 Project Authors");

        /// <param name="page">From 1.</param>
        public static string PageNumber(int page, int count) => $"{page} / {count}";

        /// <summary>Joins the lines of a text file to paragraphs. Headings in capitals and rulers stay alone.</summary>
        public static string Paragraphs(string file) =>
            Regex.Replace(file.Replace("\r", ""), @"(?<=[^\n-])(?<!^[A-Z &]{1,30})\n(?=[^\n-])", " ", RegexOptions.Multiline);

        public const int JokeCount = 4;

        /// <param name="number">Any, they come again and again.</param>
        public static string Joke(int number) => (number % JokeCount) switch
        {
            0 => In("No refunds.", "İade yok."),
            1 => In("Cash only. I am the cash.", "Sadece nakit. Kasa benim."),
            2 => In("You break it, you buy it. You buy it, you break it.", "Kıran alır. Alan da kırar."),
            _ => In("Everything is fresh. Except the milk.", "Her şey taze. Süt hariç.")
        };

        public static string Buy(int price) => In($"Buy {price}", $"Al {price}");

        /// <param name="gold">What is left, or less than 0 when there is not enough.</param>
        public static string After(int gold) => gold < 0
            ? In($"You need {-gold} more gold.", $"{-gold} altın daha lazım.")
            : In($"After that you have {gold} gold.", $"Geriye {gold} altının kalır.");

        public static string WhereItIs(bool hasSlot) => hasSlot
            ? In("It is ready for the next fight.", "Sonraki dövüşe hazır.")
            : In("It is in the bag, no slot was free.", "Yer yoktu, çantaya girdi.");

        public static string Name(Page page) => page switch
        {
            Page.Shop => In("Shop", "Dükkân"),
            Page.Skills => In("Skills", "Yetenek"),
            Page.Items => In("Items", "Eşya"),
            _ => throw new ArgumentOutOfRangeException(nameof(page), page, null)
        };

        public static string End(Run run) => run.IsWon ? In("You beat them all!", "Hepsini yendin!") : In("You lost", "Kaybettin");

        public static string HowFar(Run run) => run.IsWon ? In($"All {Enemies.All.Count} fights!", $"{Enemies.All.Count} dövüş, {Enemies.All.Count} galibiyet!") : FightNumber(run.FightIndex);

        public static string Say(Tip tip) => tip switch
        {
            Tip.OneHigherOrLower => In("One higher or\none lower fits.", "Bir büyüğü ya da\nbir küçüğü uyar."),
            Tip.Draw => In("Nothing fits?\nDraw a card.", "Uyan yok mu?\nKart çek."),
            Tip.ReadSkill => In("What is it? Hold to read.", "Ne yapar? Basılı tut, oku."),
            Tip.UseSkill => In("Tap to use it.", "Kullanmak için dokun."),
            _ => throw new ArgumentOutOfRangeException(nameof(tip), tip, null)
        };

        public static string SkillBan(int turns) => In($"No skills for {Count(turns, "turn")}", $"{turns} el boyunca yetenek yok");

        public static string WhoGoesOut => In("Who goes out?", "Sokağa kim çıkıyor?");
        public static string GoOut => In("Go out", "Sokağa çık");

        public static string Name(HeroClass hero) => hero switch
        {
            HeroClass.Warrior => In("Warrior", "Savaşçı"),
            HeroClass.Rogue => In("Rogue", "Haydut"),
            _ => throw new ArgumentOutOfRangeException(nameof(hero), hero, null)
        };

        public static string Rule(HeroClass hero) => hero switch
        {
            HeroClass.Warrior => In("Each hit it takes gives 1 sword energy.", "Aldığı her darbe 1 kılıç enerjisi verir."),
            HeroClass.Rogue => In("Keeps a spare card to swap in.", "Elindeki kartı zulasındakiyle değiştirir."),
            _ => throw new ArgumentOutOfRangeException(nameof(hero), hero, null)
        };

        public static string Name(Element element) => element switch
        {
            Element.Poison => In("Poison", "Zehir"),
            Element.Electricity => In("Electricity", "Elektrik"),
            _ => throw new ArgumentOutOfRangeException(nameof(element), element, null)
        };

        public static string Effect(Element element)
        {
            bool isPoison = element == Element.Poison;
            int first = Fight.ElementCards(element, 1);
            int most = Fight.ElementCards(element, Fight.MaxCharges);
            string tap = isPoison ? $"destroys {Count(first, "random card")}" : $"makes {Count(first, "front card")} fit yours";
            string turkishTap = isPoison ? $"rastgele {first} kartı yok eder" : $"{first} ön kartı seninkine uydurur";
            string turkishMost = isPoison ? $"{most} kart gider" : $"{most} kart uyar";
            return In(
                $"{Fight.CardsPerCharge} cards in one chain fill the ring. A tap then {tap}. With {Fight.MaxCharges} rings saved up it is {most}.",
                $"Bir zincirde {Fight.CardsPerCharge} kart halkayı doldurur. Dokununca {turkishTap}. {Fight.MaxCharges} halkayla {turkishMost}.");
        }

        /// <param name="reached">See <see cref="Progress.LongestRun"/>.</param>
        public static string LongestRun(int reached)
        {
            if (reached <= 0)
                return In("No run yet", "Henüz denenmedi");
            string howFar = reached > Enemies.All.Count
                ? In($"all {Enemies.All.Count} fights!", $"{Enemies.All.Count} dövüş, {Enemies.All.Count} galibiyet!")
                : FightNumber(reached - 1);
            return In("Longest run: ", "En uzun tur: ") + howFar;
        }

        /// <param name="index">From 0.</param>
        public static string FightNumber(int index) => In($"Fight {index + 1} of {Enemies.All.Count}", $"Dövüş {index + 1}/{Enemies.All.Count}");

        public static string Name(EnemyId id) => id switch
        {
            EnemyId.QueueCutter => In("Queue Cutter", "Kaynakçı"),
            EnemyId.SalesStaff => In("Sales Staff", "Tezgâhtar"),
            EnemyId.Landlord => In("Landlord", "Ev Sahibi"),
            EnemyId.TrafficOfficer => In("Traffic Officer", "Trafik Polisi"),
            EnemyId.AngryCustomer => In("Angry Customer", "Öfkeli Müşteri"),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <summary>What there is to know before the fight.</summary>
        public static string About(EnemyId id) => id switch
        {
            EnemyId.QueueCutter => In("Was here first. Always.", "İlk o gelmişti. Her zaman."),
            EnemyId.SalesStaff => In("Can I help you? Can I? Can I?", "Yardımcı olayım mı? Olayım mı?"),
            EnemyId.Landlord => In("The rent is due. Again.", "Kiranın günü geldi. Yine."),
            EnemyId.TrafficOfficer => In("You were going too fast.", "Çok hızlı gidiyordun."),
            EnemyId.AngryCustomer => In("Has not kept the receipt.", "Fişi saklamamış."),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <summary>What the enemy says about the end of the run.</summary>
        public static string LastWord(EnemyId id, bool isBeaten) => isBeaten ? In("I want a refund!", "Paramı geri verin!") : id switch
        {
            EnemyId.QueueCutter => In("Get in line!", "Sıraya gir!"),
            EnemyId.SalesStaff => In("Please come again!", "Yine bekleriz!"),
            EnemyId.Landlord => In("The rent was due!", "Kira günüydü!"),
            EnemyId.TrafficOfficer => In("Nothing to see here!", "Dağılın, bir şey yok!"),
            EnemyId.AngryCustomer => In("One star!", "Bir yıldız!"),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Name(SkillId id) => id switch
        {
            SkillId.Smash => In("Smash", "Paramparça"),
            SkillId.AnyCard => In("Any Card", "Ne Olsa Gider"),
            SkillId.Headbutt => In("Headbutt", "Kafa Atma"),
            SkillId.ShuffleAndHope => In("Shuffle and Hope", "Karıştır ve Dua Et"),
            SkillId.Plaster => In("Plaster", "Yara Bandı"),
            SkillId.BackDoor => In("Back Door", "Arka Kapı"),
            SkillId.ThrownSlipper => In("Thrown Slipper", "Uçan Terlik"),
            SkillId.ExpiredMilk => In("Expired Milk", "Bozuk Süt"),
            SkillId.ShockingDoorHandle => In("Shocking Door Handle", "Çarpan Kapı Kolu"),
            SkillId.CoffeeFortune => In("Coffee Fortune", "Kahve Falı"),
            SkillId.UncoveredSneeze => In("Uncovered Sneeze", "Ağzını Kapatmadan Hapşırma"),
            SkillId.ForkInTheSocket => In("Fork in the Socket", "Prizde Çatal"),
            SkillId.Vaccine => In("Vaccine", "Aşı"),
            SkillId.DetoxTea => In("Detox Tea", "Detoks Çayı"),
            SkillId.JumpStart => In("Jump-start", "Akü Takviyesi"),
            SkillId.Peek => In("Peek", "Göz Ucuyla"),
            SkillId.MicrowavedFish => In("Microwaved Fish", "Mikrodalgada Balık"),
            SkillId.FakeCharger => In("Fake Charger", "Çakma Şarj Aleti"),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        /// <param name="amount">What the skill does for this hero, see <see cref="Run.AmountOf"/>.</param>
        public static string Effect(SkillId id, int amount) => id switch
        {
            SkillId.Smash => In("Destroy a card you pick.", "Seçtiğin bir kartı yok et."),
            SkillId.AnyCard => In("The next card you take can be anything, until you draw.", "Alacağın ilk kart ne olursa olsun uyar. Kart çekince biter."),
            SkillId.Headbutt => In("Destroy the front card of the longest column that is not locked.", "Kilitli olmayan en uzun sütunun ön kartını yok et."),
            SkillId.ShuffleAndHope => In("All front cards get new numbers.", "Bütün ön kartların sayısı değişir."),
            SkillId.Plaster => In($"Heal {amount}.", $"{amount} can kazan."),
            SkillId.BackDoor => In("Send a front card to the back of its column.", "Bir ön kartı sütununun en arkasına gönder."),
            SkillId.ThrownSlipper => In($"Destroy a card you pick. A charging enemy waits {Count(amount, "more turn")}.", $"Seçtiğin bir kartı yok et. Hazırlanan düşman {amount} el daha bekler."),
            SkillId.ExpiredMilk => In($"Destroy the front {Count(amount, "card")} of a column.", $"Bir sütunun öndeki {amount} kartını yok et."),
            SkillId.ShockingDoorHandle => In("Destroy a card you pick. ", "Seçtiğin bir kartı yok et. ") + (amount == 1
                ? In("1 card under it changes to fit your card.", "Altındaki 1 kartı da seninkine uydur.")
                : In($"{amount} cards under it change so that you can take both.", $"Altındaki {amount} kart, ikisini de alabileceğin şekilde değişir.")),
            SkillId.CoffeeFortune => In($"See the enemy's next {Count(amount, "card")}.", $"Düşmanın sıradaki {amount} kartını gör."),
            SkillId.UncoveredSneeze => In("Destroy a card and the front cards beside it", "Bir kartı ve iki yanını yok et.") + (amount > 0
                ? In($", and {Count(amount, "random card")}.", $" Rastgele {amount} kart daha gider.")
                : In(".", "")),
            SkillId.ForkInTheSocket => amount == 1
                ? In("1 front card changes to fit your card.", "1 ön kartı seninkine uydur.")
                : In($"{amount} front cards change so that you can take them one after another.", $"{amount} ön kart, art arda alabileceğin şekilde değişir."),
            SkillId.Vaccine => In($"Get {amount} armor. The next enemy card with no damage on it does nothing.", $"{amount} zırh kazan. Düşmanın hasar yazmayan ilk kartı boşa gider."),
            SkillId.DetoxTea => In($"Heal {Skills.FreeHeal} and destroy {Count(amount, "random card")}.", $"{Skills.FreeHeal} can kazan, rastgele {amount} kartı yok et."),
            SkillId.JumpStart => In($"Get {amount} of each other energy.", $"Diğer enerjilerin her birinden {amount} kazan."),
            SkillId.Peek => In("Turn over the card behind every front card.", "Her ön kartın arkasındaki kartı aç."),
            SkillId.MicrowavedFish => In($"Destroy {Count(amount, "random card")}.", $"Rastgele {amount} kartı yok et."),
            SkillId.FakeCharger => amount > 0
                ? In("Get a new card that fits a front card. Your chain goes on.", "Ön kartlardan birine uyan yeni bir kart al. Zincirin bozulmaz.")
                : In("Get a new card. Your chain goes on.", "Yeni bir kart al. Zincirin bozulmaz."),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Name(ItemId id) => id switch
        {
            ItemId.BluntBreadKnife => In("Blunt Bread Knife", "Kör Ekmek Bıçağı"),
            ItemId.BrokenSelfieStick => In("Broken Selfie Stick", "Kırık Selfie Çubuğu"),
            ItemId.LastSipOfCoughSyrup => In("Last Sip of Cough Syrup", "Dibi Kalmış Öksürük Şurubu"),
            ItemId.WornOutShoe => In("Worn-out Shoe", "Parmağı Çıkmış Ayakkabı"),
            ItemId.LastToiletRoll => In("Last Toilet Roll", "Son Tuvalet Kâğıdı"),
            ItemId.DoNotDisturbSign => In("Do Not Disturb Sign", "Rahatsız Etmeyin Kartı"),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Effect(ItemId id) => id switch
        {
            ItemId.BluntBreadKnife => StartWith($"{Fight.ItemEnergy} sword energy", $"{Fight.ItemEnergy} kılıç enerjisiyle"),
            ItemId.BrokenSelfieStick => StartWith($"{Fight.ItemEnergy} staff energy", $"{Fight.ItemEnergy} asa enerjisiyle"),
            ItemId.LastSipOfCoughSyrup => StartWith($"{Fight.ItemEnergy} potion energy", $"{Fight.ItemEnergy} iksir enerjisiyle"),
            ItemId.WornOutShoe => StartWith($"{Fight.ItemEnergy} mask energy", $"{Fight.ItemEnergy} maske enerjisiyle"),
            ItemId.LastToiletRoll => StartWith($"{Fight.ItemArmor} armor", $"{Fight.ItemArmor} zırhla"),
            ItemId.DoNotDisturbSign => In("The enemy skips its first turn.", "Düşman ilk elini pas geçer."),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        public static string Name(EnemyCard card) => card.Id switch
        {
            "QuickQuestion" => In("Just one quick question", "Bir şey sorup çıkacağım"),
            "HereFirst" => In("I was here first", "Ben önce geldim"),
            "SavedMyPlace" => In("My friend saved my place", "Arkadaşım yerimi tutuyordu"),
            "SuitsYou" => In("It suits you", "Size çok yakıştı"),
            "NeedABag" => In("Need a bag?", "Poşet ister misiniz?"),
            "CanIHelp" => In("Can I help you?", "Yardımcı olayım mı?"),
            "OfferEndsToday" => In("Offer ends today", "Kampanya bugün bitiyor"),
            "RentDay" => In("Rent day", "Kira günü"),
            "RentIncrease" => In("Rent increase", "Kira zammı"),
            "SonMovesIn" => In("My son is moving in", "Oğlum taşınacak"),
            "DepositDeduction" => In("Deposit deduction", "Depozito kesintisi"),
            "NailInTheWall" => In("You put a nail in the wall", "Duvara çivi çakmışsın"),
            "RedLight" => In("Red light", "Kırmızı ışık"),
            "RoadClosed" => In("Road closed", "Yol kapalı"),
            "Ticket" => In("Ticket", "Ceza"),
            "PullOver" => In("Pull over", "Sağa çek"),
            "SpeedCamera" => In("Speed camera", "Radar"),
            "GetTheManager" => In("Get me the manager", "Bana müdürü çağırın"),
            "LostTheReceipt" => In("I lost the receipt", "Fişi kaybettim"),
            "PostAboutThis" => In("I will post about this", "Bunu internete yazacağım"),
            "IAmTheCustomer" => In("I am the customer", "Müşteri benim"),
            "BoughtAYearAgo" => In("I bought it a year ago", "Geçen sene almıştım"),
            "ExchangeThis" => In("Exchange this", "Bunu değiştirin"),
            "Unbelievable" => In("Unbelievable", "İnanılır gibi değil"),
            _ => throw new ArgumentOutOfRangeException(nameof(card), card.Id, null)
        };

        /// <param name="bonus">Extra damage of its hit.</param>
        public static string Effect(EnemyCard card, int bonus)
        {
            int damage = card.Damage + bonus;
            return card.Effect switch
            {
                EnemyEffect.Damage => In($"{damage} damage", $"{damage} hasar"),
                EnemyEffect.DamageAfterLongChain => In($"{damage} damage if your chain is longer than {Fight.LongChain}", $"Zincirin {Fight.LongChain} karttan uzunsa {damage} hasar"),
                EnemyEffect.GoldOrDamage => In($"{card.Amount} gold or {damage} damage", $"{card.Amount} altın ya da {damage} hasar"),
                EnemyEffect.TakeGold => In($"Takes {card.Amount} gold", $"{card.Amount} altın alır"),
                EnemyEffect.BanSkills => SkillBan(card.Amount),
                EnemyEffect.AddCards => In($"Adds {Count(card.Amount, "card")}", $"{card.Amount} kart ekler"),
                EnemyEffect.TakeEnergy => In($"Takes {card.Amount} of your highest energy", $"En yüksek enerjinden {card.Amount} alır"),
                EnemyEffect.NextHitStronger => In($"The next hit does {card.Amount} more damage", $"Sonraki darbe {card.Amount} fazla vurur"),
                EnemyEffect.LockColumn => In($"Locks a column for {Count(card.Amount, "turn")}", $"Bir sütunu {card.Amount} el kilitler"),
                EnemyEffect.NewNumbers => In("All front cards get new numbers", "Bütün ön kartların sayısı değişir"),
                _ => throw new ArgumentOutOfRangeException(nameof(card), card.Effect, null)
            };
        }

        private static string StartWith(string gain, string turkishGain) => In($"Start every fight with {gain}.", $"Her dövüşe {turkishGain} başla.");

        private static string In(string english, string turkish) => Language == Language.Turkish ? turkish : english;

        private static string Count(int amount, string thing) => amount == 1 ? $"1 {thing}" : $"{amount} {thing}s";
    }
}
