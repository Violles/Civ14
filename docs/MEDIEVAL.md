# Civ14: Середньовіччя й магія

Форк [Civ13/Civ14](https://github.com/Civ13/Civ14), обрізаний до середньовічної епохи, з доданою системою магії.
Увесь власний код лежить у теках `_Medieval`, щоб легко підтягувати оновлення з Civ14.

## Що змінено відносно Civ14

### Епоха

- Раунд одразу стартує в **епосі 2** (середньовіччя: залізо, алебарди, доменна піч), і піднятися вище неї не можна.
  Керують цим CVar-и в `[medieval]` (див. `Resources/ConfigPresets/Civ/production.toml`):

  | CVar | За замовчуванням | Значення |
  |---|---|---|
  | `medieval.research_start` | `200` | рівень досліджень на старті (епоха = рівень / 100) |
  | `medieval.research_cap` | `299` | стеля; `800` повертає стоковий прогрес Civ14 |
  | `medieval.enforce_age` | `true` | сервер відхиляє рецепти не своєї епохи |

- **Серверна перевірка епохи.** У стоковому Civ14 рецепти інших епох лише ховаються в клієнтському меню,
  тож модифікований клієнт міг би їх скрафтити. Тепер це перевіряє сервер (`ConstructionSystem.Initial.cs`).
- **Карти:** у пулі лишилися тільки `Nomads` (пісочниця) і `Camp` (англійці проти французів за замок).
  Видалено карти й пресети: Camp WW2, Opushka, Hotel, Valley, Gulag14.
- Сучасні прототипи (вогнепальна зброя, ролі WW2 тощо) **поки лежать у коді**, але недоступні:
  їх не можна скрафтити, а карт із цими ролями немає. Повне видалення — наступний етап (див. нижче).

### Магія

Мана є в кожного гравця, але заклинання треба вивчити з книги.

- **Мана:** 100 максимум, на старті 50, відновлюється 0,5/с (з нуля до повної — трохи більше 3 хвилин).
  Видно як флакон в колонці алертів праворуч; точне число показує огляд самого себе (Shift+клік).
- **Книги заклинань** (меню крафту → категорія *Magic*, тільки в Nomads, не в TDM).
  Читання книги в руці займає 20 с (книга вогника — 10 с) і назавжди дає заклинання. Після цього книга порожніє.

| Заклинання | Мана | Перезарядка | Ефект | Книга (матеріали) |
|---|---|---|---|---|
| Wisp of Light | 10 | 30 с | світляк на 3 хвилини | 3 шкіри + 5 тканини |
| Firebolt | 40 | 20 с | вогняний снаряд: 15 опіку, підпал, слабкий вибух | 5 шкіри + 2 золота |
| Mend | 35 | 12 с | лікує впритул (себе чи іншого): −15 удар/різ/проникнення, −10 опік | 5 шкіри + 2 срібла |
| Blink | 30 | 25 с | телепорт до 8 клітин у видиму точку | 5 шкіри + 3 срібла |
| Ward | 40 | 30 с | стіна сили з трьох клітин на 12 с | 5 шкіри + 10 каменю + 1 золото |

Під час касту персонаж вигукує латинську інкантацію (`FIAT LUX!` тощо).

## Де що лежить

```
Content.Shared/_Medieval/MedievalCVars.cs               CVar-и
Content.Shared/_Medieval/Magic/ManaComponent.cs         пул мани
Content.Shared/_Medieval/Magic/ManaCostComponent.cs     ціна заклинання (вішається на дію)
Content.Shared/_Medieval/Magic/ManaSystem.cs            реген, алерт, оплата заклинань
Content.Shared/_Medieval/Magic/MedievalSpellSystem.cs   нові заклинання (Mend)
Content.Shared/_Medieval/Magic/MedievalSpellEvents.cs   події нових заклинань
Content.Server/_Medieval/Magic/ManaSpawnSystem.cs       видає ману кожному гравцю при спавні
Content.Shared/Civ14/CivResearch/CivResearchSystem.cs   (змінено) стеля епохи + перевірка рецептів
Content.Server/Construction/ConstructionSystem.Initial.cs (змінено) серверна перевірка епохи
Resources/Prototypes/_Medieval/Magic/                   заклинання, книги, рецепти, алерт
Resources/Locale/en-US/_Medieval/medieval.ftl           тексти
Resources/Textures/_Medieval/Interface/Alerts/mana.rsi  іконка мани
Content.IntegrationTests/Tests/_Medieval/MedievalTest.cs тести
```

### Як додати нове заклинання

1. Додайте дію в `Resources/Prototypes/_Medieval/Magic/spells.yml` з компонентом `ManaCost`.
   Можна брати будь-яку стокову подію SS14 (`ProjectileSpellEvent`, `InstantSpawnSpellEvent`,
   `TeleportSpellEvent`, `WorldSpawnSpellEvent`, `KnockSpellEvent` …) або написати свою
   за зразком `HealSpellEvent` + `MedievalSpellSystem`.
2. Додайте книгу й рецепт у `tomes.yml`.
3. Додайте ID дії в `SpellsCostManaTest` у `MedievalTest.cs`. Тест не дасть забути про ціну в мані.

Як мана вбудована: стокова магічна система SS14 перед кожним кастом піднімає `BeforeCastSpellEvent`
на сутності-дії. `ManaSystem` слухає цю подію на `ManaCostComponent`, і якщо мани не вистачає, скасовує каст.
Тому чужий код магії правити не довелося.

## Збірка

Як і в Civ14: `python RUN_THIS.py`, потім `dotnet build`, далі `runserver` / `runclient`.
GitHub Actions (`.github/workflows/build-test.yml`) на кожен пуш збирає проєкт, ганяє юніт-тести,
YAML-лінтер та інтеграційні тести.

## Наступні кроки

- Повністю видалити сучасний контент (вогнепальна зброя, ролі й фракції WW2/холодної війни/сучасності), перевіряючи лінтером.
- Зілля мани (реагент + ефект `ChangeMana` — API вже є в `ManaSystem`).
- Роль придворного мага для TDM-карти Camp.
- Українська локалізація.
