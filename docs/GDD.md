# Plantita: Game Design Document (draft v0.3)

> Draft for review. Items marked **(guess)** are assumptions to confirm or change. All numbers are starting points for tuning, not final balance.
>
> **What changed from v0.2:** the game is now a commercial houseplant nursery. You grow nine real houseplants from cuttings, plugs or seed to a sellable pot size over weeks and months, then sell them through three channels with different margins and speeds. Orders become supermarket contracts, days become ~3 real seconds, and seasons, energy bills and an upgrade tree drive the long game. Sections 2 to 7 are new; section 8 maps the M0 to M3 code onto the new design.

**Working title:** Plantita

**Goal:** a small, polished Unity sim built solo that shows a studio clean, data-driven Unity architecture, not just a playable toy. M0 to M3 are done (~3.5 weeks); about 4 weeks remain **(guess: part-time, ~15 to 20 h/week)**.
**Engine target:** Unity 6.7 LTS, URP, C#, Rider. New Input System. 3D low-poly, perspective camera at a 45° yaw for an old-isometric-sim feel.
**Art:** free CC0 assets (see section 10). No custom art beyond simple kitbashing.

### Who this is for
- **Primary:** [Mythwright, Senior Engineer](https://apply.workable.com/mythwright/j/6C24211C71/), a Steam publisher/developer of simulation, management and strategy games. A nursery business sim with interacting systems (seasons, energy, growth, cash flow) is a direct match.
- **Secondary:** indie and mobile Unity roles: touch input, UI that scales across screens, a performance budget that holds on a mid-range phone.

| Mythwright posting asks for | Where the prototype shows it |
|---|---|
| Scalable, systemic architecture in Unity | Pure C# sim core in its own assembly; seasons, energy price, heating, light and water all feed one growth model through small interfaces; event-driven views (M1 to M5) |
| Rapid prototyping and live iteration | All balance in ScriptableObjects read live during Play (done in M3); in-game debug panel for time scale, skipping to a season, spawning stock, energy price shocks (M6) |
| Designers and artists iterating without an engineer | Species editor with validation, growth-time preview in game minutes and a unit-economics readout per channel; new species, upgrades and events added with no code (M5, M6) |
| Optimisation | 500+ plant stress scene profiled with before/after numbers; batched rendering of trays (M7) |
| Build servers, source control, stable builds | GitHub repo with LFS, PR workflow; GameCI runs tests and builds on push (M0, M6) |
| Data, telemetry and playtest feedback loops | Weekly profit and loss, cash curve, energy spend and sales per channel logged to local JSON; editor window charts runs for balancing (M6) |
| Integrating third-party assets | CC0 houseplant set plus kitbashed species brought into one look with an import preset and validator (M4, M7) |
| DLC and port releases | Variant lines (variegated cultivars) as an Addressables content pack, mock "DLC" (stretch); desktop-to-Android port (M7) |
| Feasibility input and briefing contractors | `docs/` tech notes per system (trade-offs, what was cut and why) and an asset integration guide (M6, M7) |

---

## 1. Concept

**Fantasy:** you run a small commercial glasshouse nursery. You don't grow plants to order like a barista makes coffee; you start batches from cuttings, plugs or seed, grow them on to a sellable size over weeks and months, and decide where to sell them. Cheap and fast to a supermarket, better money from independent garden shops, or the best price selling direct to customers, at the cost of time and bench space.

**The tension:** every plant on a bench costs heat, water, space and your attention until it's sold. Fast cash vs. high margin, cheap propagation vs. quick plugs, manual effort vs. automation spend, and a winter energy bill that can sink a nursery that over-expanded in summer.

**Why it's a better fit than v0.2:** it's a grounded, distinctive business sim rather than a generic order-filling loop, which suits a sim/management publisher. Growth times measured in weeks give the long-term planning and compounding investment that management games are built on. Most M0 to M3 code carries over (section 8).

---

## 2. The nine species

Values from Adam's reference table are used as flavour and as the basis for tuning. "Game days" use the midpoint of each real range, except the orchid, which uses the full 18 months so it lands around 30 minutes. The last four rows (ZZ Plant, Yucca, Succulent pot, Cactus) were added because the CC0 art set includes them; their values are researched estimates **(guess)**, not from the reference table.

| Species | Real time to sellable | Game days (guess) | Minutes at 1x / 3x | Light | Water | Heat | Supermarket net margin | Propagation | Role in the game |
|---|---|---|---|---|---|---|---|---|---|
| **Golden Pothos** (*Epipremnum aureum*) | 8 to 14 weeks | 70 | 3.5 / 1.2 | Low to bright indirect | Moderate, every ~5 days | 18 to 26 °C; chills < 12 °C | 14 to 22% | Stem cuttings from mother stock; plugs | Bread and butter. Fast, forgiving, first cash. |
| **Peace Lily** (*Spathiphyllum*) | 16 to 24 weeks | 140 | 7.0 / 2.3 | Bright shade | **High**, every ~2 days | 18 to 25 °C; min night 13 °C | 10 to 16% | Plugs; division of mother stock | Thirsty. The plant that makes you want irrigation. |
| **Swiss Cheese Plant** (*Monstera deliciosa*) | 20 to 36 weeks | 196 | 9.8 / 3.3 | Bright indirect | Moderate, every ~5 days | 18 to 27 °C; likes humidity | 12 to 20% | Cuttings; plugs | Bulky. Takes a big pot and lots of bench; sells well direct. |
| **Snake Plant** (*Sansevieria trifasciata*) | 24 to 40 weeks | 224 | 11.2 / 3.7 | Low to bright indirect | **Very low**, every ~14 days; overwatering rots | 16 to 24 °C; min night 13 °C | 14 to 22% | Division; leaf cuttings | Low-maintenance and cheap to heat, but slow. Punishes careless watering. |
| **Moth Orchid** (*Phalaenopsis*) | 12 to 18 months | 540 | 27 / 9 | Bright filtered | Low to moderate, weekly | High + humidity; **needs ~3 weeks of cool nights (< 18 °C) to spike** | 6 to 14% | Plugs only (flasking is a lab job) | The long bet. Low supermarket margin, big direct-sale price if it's in flower. |
| **ZZ Plant** (*Zamioculcas zamiifolia*) | 30 to 40 weeks | 245 | 12.3 / 4.1 | Low to bright indirect | **Very low**, every ~14 to 21 days; rots if overwatered | 18 to 26 °C; min 15 °C | 15 to 22% | Division; leaf cuttings (slow to root) | Premium "unkillable" plant. Slow and warmth-loving, but almost no watering, so ideal for an unautomated bench. Sells well direct. |
| **Yucca** (*Yucca elephantipes*) | 12 to 20 weeks | 112 | 5.6 / 1.9 | Bright, direct OK | Low, every ~7 days | 10 to 27 °C; tolerates down to 7 °C | 12 to 18% | Rooted cane plugs (imported canes) | Cold-tolerant and quick, so it's the winter crop for an unheated zone. Tall, so only 4 per slot. |
| **Succulent pot** (mixed *Echeveria*, *Crassula*) | 10 to 16 weeks | 91 | 4.6 / 1.5 | Full sun | **Very low**, every ~10 days | 10 to 27 °C; min 5 °C | 18 to 25% | Leaf cuttings from mother stock (cheap, reliable) | Tiny, cheap and fast: 24 per slot. Impulse buy that shines in the plant shop. Needs the brightest bench, so it suffers in winter without grow lights. |
| **Cactus** (*Mammillaria*, *Opuntia*) | 20 to 30 weeks | 175 | 8.8 / 2.9 | Full sun | **Minimal**, every ~14 days; almost none in winter | 10 to 30 °C; min 5 °C; likes a cool, dry winter | 15 to 25% | Offsets from mother stock; seed | Slow but costs almost nothing to keep: cheap to heat, rarely watered, 24 per slot. A low-risk filler that rewards patience. |

**Tuning knob:** a global `GrowthTimeScale` (default 1.0) on the economy settings scales all grow times if playtests show the slow species drag **(guess: likely to land around 0.6 to 0.8)**.

**Unlocking species (decided):** a new game starts with Pothos and Succulents (fast, cheap, forgiving). The others arrive in tier groups as the nursery grows: Snake Plant, Yucca and Cactus; then Peace Lily, ZZ Plant and Monstera; then Moth Orchid. See section 7b for how tiers are earned.

**Batches, not single plants:** each bench slot holds a **tray of one species**. A tray has two sizes: one while rooting and as young plants, and one once finished (and overgrown), because a tray only changes its count when it's potted on. The young size is twice the finished size, so potting on always fills exactly two trays: Pothos, Yucca and Monstera 8 young / 4 finished; Snake Plant, ZZ Plant, Peace Lily and Orchid 12 / 6; Succulent and Cactus 24 / 24 (potting on stays in the slot). Each stage model shows one plant per plant in a full tray, and a tray that loses plants (seed that didn't come up, a part sale) shows the gaps. A commercial nursery grows in batches, it keeps tap counts sane, and the sim treats a tray as one growing unit with a count. 500+ plants in the stress test means roughly 50 to 80 trays **(guess, depends on the species mix)**.

---

## 3. Time scale

**Decision: 1 game day = 3 real seconds at 1x** (12 sim ticks of the existing 4 Hz clock). Speeds: pause, 1x, 3x, plus a debug-only 20x.

| Unit | Real time at 1x | At 3x |
|---|---|---|
| Day | 3 s | 1 s |
| Week | 21 s | 7 s |
| Season (13 weeks) | 4.6 min | 1.5 min |
| Year | 18 min | 6 min |

**Why this speed:**
- Something meaningful happens every week (~21 s): a delivery slot, a batch ready, a price change. That's the beat of the game, not the day.
- A first Pothos batch pays out in ~3.5 minutes, so a new player sees the full loop early. An orchid takes 18 months, about 27 minutes at 1x, landing in the second year as a reward for planning.
- One in-game year at 3x is ~6 minutes, so a reviewer can watch all four seasons in one sitting.
- Faster (e.g. 1 to 2 s/day) makes the 2 to 14 day watering cycles a blur; slower (5 to 10 s/day) pushes the orchid to 45+ minutes and a first Pothos payout past 6 minutes.
- At 3 s/day the thirstiest plant (Peace Lily, every ~2 days) needs a tap every ~6 s per tray at 1x, which is busy enough to make irrigation feel worth buying.

**Pacing tools so it doesn't feel like waiting:**
- **Weekly summary** at each Monday dawn: income by channel, costs (energy, wages, supplies), profit, cash, what's ready next week, energy price forecast. Shown as a non-blocking card at 1x/3x; pauses only if the player turns that on.
- **Tray bubbles, no pause:** a small icon bubble with a terracotta ring and a tail pointing at its tray springs in (ease-out-elastic) above a tray when it's ready to sell, thirsty, too dry, cold, overheated, or (for mother stock) ready for cuttings. The game never pauses for these, so the player is interrupted less. Bubbles can't be tapped; one goes as soon as its need is met. Several needs on one tray show the most urgent first. "Thirsty" is a warning for the last quarter of a species' own watering cycle, so it never shows straight after watering, even for thirsty species like Peace Lily.
- **Alert stack, no pause:** nursery-wide events (contract offers, price spikes, free-plant opportunities, swaps) appear as cards in a stack on the right of the screen, many with a timeout. See section 6b. Only frost warnings can optionally pause (toggle, off by default).
- **Nursery status (top right; across the top on a portrait phone):** pause, play and fast-forward, then a season icon (🌸 ☀️ 🍂 ❄️), "Wk 12 · Yr 1" over a seven-segment week bar that fills one segment a day, money beside a large £ icon, and the outside temperature.
- **Plant status:** tapping a tray or mature plant opens a small popup to the left of it, or to the right when there is no room on the left (springs in with an ease-out-back). It shows the name and count, a status line (Rooting, Young plants, Ready for potting, Growing to maturity, Ready to sell, Overgrown) and stars; an age leaf that fills through the growth stages under four stage dots; a water droplet that fills with the water left before the plant gets thirsty, scaled per species, with a terracotta outline once it is dry; four light lozenges (shade, dim, indirect, bright) with a heart over the band the plant needs; and a 10–30 °C thermometer (bulb on the left) with ticks at the plant's ideal range. Its actions are textless icons (watering can, pot, shears): hold one, drag it onto a tray and let go to do it; the popup then stays closed until the next tap, and comes back only if the drag was cancelled. The tray under the drag is outlined eucalyptus green where the action works and terracotta where it doesn't; letting go anywhere else cancels.
- **Buy and Sell drawers (bottom left):** two large buttons stacked in the bottom-left corner, Buy (a seed packet and trowel in tender-shoot green) over Sell (a potted plant with a £ tag in eucalyptus). Each opens a full-height drawer beside the buttons (below the status bar in portrait), with its tabs in a strip down the drawer's right edge; while it's open its button shows a quiet "<" chevron. Tapping the button again, the greenhouse or anything outside the drawer closes it, and opening one drawer closes the other and the plant status popup. Everything in the Buy drawer is dragged onto a tray: hold a card for a moment, then drag; the drawer steps aside while you drag, closes when the drop does something and comes back if you let go somewhere that doesn't work. The tray under the drag gets the same green or terracotta outline as plant status actions.
  - **Buy → Plants:** one row per species, sorted by unlock tier and then cheapest first, with a card for each way to buy it: Seed, Young plants, Mature plant. Drag a card onto an empty tray to buy it there. Cards you can't afford show their price in terracotta; locked cards show a padlock and "Grow first" (see the unlock rule in section 6).
  - **Buy → Equipment:** the **Bench space** card. Drag it onto an empty space on the bench to buy that slot; while dragging, every space that can be bought gets a faint outline. Once the whole bench is owned it shows "Nothing to buy yet" until upgrades arrive (section 7). Single-placement equipment will grey out once bought.
  - **Sell → Supermarkets:** the supermarket order board. Each card shows the plant, how many, the minimum stars and the price in whole pounds, with a green **Ready** once the ready trays hold enough, or "8 more needed". **Sell** lights up only when it can be filled and fills it in one go from the ready trays, lowest qualifying stars first (an order pays the same whatever the stars), then the smallest trays to free their slots. No partial deliveries. **×** bins an order. Nothing is accepted in advance, so the player can never commit to an order they can't fill.
  - **Sell → Local shops:** the same board for local shops: smaller orders that pay more.
  - **Sell → My shop:** locked until the plant shop opens (M5).
  - **Orders (decided):** every order is a one-off with no deadline. Each board tops up to its limit (3 to start) at the start of every week, and an order stays until it's filled or binned. Filling one raises reputation with that channel. The Sell button carries a badge while any order is ready.
  - **Order board outside (decided):** a noticeboard on the grass at the front right of the glasshouse, on screen from the start without covering a tray. Tapping it opens the Sell drawer, and a coin bubble floats over it while an order is ready. The Sell button stays as the shortcut on small screens.
  - **Whole pounds (decided):** every price the player sees or pays is whole pounds: stock, potting on, bench space and orders. Per-plant rates keep their pence underneath and only totals are rounded, never below £1. The wallet keeps pence.

---

## 4. Core loop

**Moment to moment (seconds):** tap a tray to see its status, then drag its watering can, pot or shears onto a tray to water, pot on or take cuttings; read the bubbles over trays (ready, thirsty, dry, cold, hot, cuttings ready); tap Sell on a ready order in the Sell drawer.

**Week to week (~21 s):**
1. Read the weekly summary and the new orders on the board.
2. Start new batches: drag seed, young plants or a mature plant from the Buy drawer onto an empty bench slot, or take cuttings from mother stock.
3. Pot on trays that reached liner size (needs pots and compost, frees nothing, takes more space).
4. Allocate finished stock: supermarket orders, local shop orders, or the direct-sale display.
5. Adjust heating targets per zone as the season turns; respond to price spikes.
6. Spend profit on upgrades.

**Season to season (minutes):**
- Spring: cheap energy, good light, fastest growth. Expand.
- Summer: no heating, but faster drying and overheating risk; shading and ventilation matter.
- Autumn: cool nights trigger orchid spikes; stock up before winter.
- Winter: low light slows growth, heating is the biggest cost, energy prices peak. Decide what's worth keeping warm.

**Goals: sandbox, no time limit.** Soft goals are the four nursery tiers (Hobby Grower → Market Grower → Garden Centre Supplier → Regional Supplier), earned through reputation with buyers and suppliers plus nursery upgrades (section 7b). There is no game over, which suits short mobile sessions.

**Going broke and starting from zero (same save):**
- Purchases can't take cash below £0. Weekly bills you can't cover go on a small **overdraft** that is repaid automatically from the next sales, with modest interest.
- **Bust** = overdrawn *and* no trays growing or for sale *and* no mother stock. Mother plants can't die (section 6b), so this only happens if the player sells their last mother. Free income (mother cuttings, the weekly market, free-plant events) means being broke is a slowdown, not a wall.
- **Fresh Start** is an opt-in reset, never a game over. It's offered when bust and is always available from the menu: the debt is written off, you get the starter kit (one Pothos mother plant and a tray of cuttings, the same as a new game), and you keep your glasshouse, upgrades, unlocked species and tier. Reputation takes a hit **(guess: −25%)**.
- Before that point, the player can always raise cash by selling an upgrade back at 50% **(guess)**.
- Fresh Starts are counted in telemetry and on the stats screen, so balance problems show up in playtests.

### What the player does across weeks (the answer to "what are they doing?")
| Activity | How often | Removed or eased by |
|---|---|---|
| Watering trays | Every 2 to 14 days per species | Drip irrigation, capillary benches, staff |
| Potting on liners to finished pots | Once per batch | Potting machine, staff |
| Taking cuttings / dividing mother stock | Every few weeks per mother plant | Propagation room (faster rooting) |
| Moving trays between zones (warm, cool, shaded, bright) | Seasonally, and for orchid cool spells | Zone controls, cool room |
| Choosing where to sell each batch | Each ready batch | Standing supermarket contract (auto-allocate) |
| Managing heat and energy | Each season, plus price spikes | Insulation, boiler, thermal screen |
| Spending on upgrades | Most weeks | Never; this is the point |

---

## 5. Sales channels

| Channel | Price vs. base | Speed | How it works | Unlock |
|---|---|---|---|---|
| **Supermarket contract** | ×1.0 (margins from the table: 6 to 22%) | Fastest: paid on delivery | Order board: "40 Pothos, 2★+, £90". One-off orders, filled in one go. Filled from ready trays on the benches and in the **stock room**. | Tier 2 (supermarkets want volume and consistency) |
| **Independent shop buyers** | ×1.6 **(guess)** | 1 to 2 weeks | Smaller one-off orders on the same board, filled from the benches and the **stock room**. Paid on filling. A van adds more local buyers. | Start (one local buyer) |
| **Direct to customer** | ×2.5 **(guess)**, more for orchids in flower and 3★ | Slowest: a few plants a day | Your own **plant shop**: move mature plants onto its shelves and they sell gradually by daily footfall (higher at weekends, in spring and at Christmas). Unsold stock keeps costing heat and water and slowly loses quality. Web advertising raises footfall. | Unlock the shop room by saving up for it |

**Rooms (where finished plants go):**
- **Glasshouse:** benches where everything grows. Plugs, seed and cuttings are planted straight into bench slots (no inventory).
- **Stock room:** ready trays moved off the benches to free bench space while they wait for an order. Orders take plants from the benches and the stock room alike. It holds 2 trays to start, and shelving adds 4. Plants there don't grow and need no care, but they keep ageing, so the room is a short-term buffer, not free storage. Move a ready tray here with the To stock button on its card.
- **Plant shop:** an empty room next to the glasshouse that the player unlocks for a one-off cost **(guess: £3,000)**. Mature plants are moved onto its shelves and sell to walk-in customers at direct prices. It starts small; shelves, a till upgrade and advertising raise capacity and footfall. The shop adds a **weekly rent** (shop rates and utilities, **guess: £60/week**). At direct prices a Pothos clears about £5 profit, so the shop breaks even at ~12 sales a week against ~20 to 30 a week of starting footfall. A well-stocked shop is clearly worth it, and an empty one costs money. The player can **mothball** the shop (e.g. over a quiet winter) to pause rent at the cost of losing its footfall build-up. Tune rent and the direct multiplier together.
- All three rooms are visible in one scene so the player can see stock flow from bench to stock room or shop.

**Stock ageing:** a finished tray stays "prime" for a few weeks, then becomes overgrown and loses one star per few weeks unless potted on to a larger, more valuable size. This stops hoarding for the direct channel from being free.

**Reputation:** four scores, earned and lost separately **(guess at the split)**:
- **Supermarket:** filled orders. Raises order size.
- **Independent buyers:** filled local shop orders. Brings more buyers.
- **Customers:** shop and market sales, more for 3★ and plants in flower. Raises shop footfall.
- **Supplier (trade account):** buying plugs regularly and paying bills on time. Falls slowly while overdrawn. Real wholesale propagators only open specialist ranges to established accounts, so this one gates species.
- Reputation can fall, but a tier once reached is never lost (Fresh Start keeps it too).

---

## 6. Costs, seasons and energy

**Running costs (charged weekly):**
- **Heating:** `max(0, zoneTarget − outsideTemp) × heatedArea × heatLoss × energyPrice`. Outside temperature follows a seasonal curve plus daily noise.
- **Energy price:** a seeded random walk around a seasonal baseline (winter peak), with rare shocks ("supplier price rise, +40% for 6 weeks"). A fixed-price tariff upgrade trades a premium for certainty.
- **Water:** small per watering; larger with misting.
- **Supplies:** pots, compost and labels per potting on; plugs per batch.
- **Wages:** per staff member per week.
- **Overheads:** flat weekly rent **(guess)** so standing still costs money. The plant shop adds its own rent once opened.

**Supply choices:**
| Source | Cost | Speed | Notes |
|---|---|---|---|
| Seed | Cheapest | Slowest (+ a germination stage) | Variable germination; not for orchids |
| Plug (bought young plant) | Highest | Skips propagation; planted instantly | The only route for orchids |
| Cutting/division from **mother stock** | Free after buying the mother | Medium | Mother plants take bench space and give N cuttings every few weeks. The cash-saving route Adam described. |

**Player-facing names:** the HUD calls plugs "young plants" and mother stock "mature plants"; plug and mother stay as the code names.

**Unlock rule (decided):** the supplier sells a species' young plants only once the player has grown that species to young plants themselves, and mature plants only once they've grown it to maturity. Any tray counts, however it was started, and reaching a later stage counts for the earlier ones too. Seed is always on sale. A species with no seed stage sells its young plants from the start, since there'd be no way to grow them first. When growing a species unlocks something, a toast says it's now in the Buy drawer.
- *Why:* it makes the first batch of each species a small achievement and keeps the cheap-but-slow routes relevant early on, instead of buying straight to the fastest route.

**Bench space (decided):** a new nursery owns a 2×2 block of slots at the front-left of the bench, across the first two rows, so the player meets two light levels straight away. The other slots are just empty floor, with no tray until bought, and take no plants, free plants included. Each extra slot is bought from Buy → Equipment and placed by dragging, at **£50 for the first, then 30% more each time (guess)**: about £1,100 for the remaining eight on a 4×3 bench. Prices and the starting block are tunable in the economy settings.
- *Why:* watering twelve trays by hand from the start is a chore. Starting small keeps the early game light, and by the time the bench is full the player can afford irrigation upgrades.

**No plant inventory (decided):** plugs, seed and cuttings go straight into an empty bench slot when bought or taken; there is no stockroom of live material.
- *Why:* bench space is the core constraint, and an inventory would let players dodge it by stockpiling. It also saves an inventory UI, drag-from-inventory input and extra save state, and every purchase stays one drag from the Buy drawer onto a slot, which suits touch.
- *Cost:* you can't bulk-buy ahead of a price change or take cuttings with no free slot. Mother stock covers the second case: when ready it **holds** its cuttings on the plant for a couple of weeks (shown as a ready icon), then they get leggy and the count drops. That gives the timing pressure without a storage system.
- *Not chosen, an inventory:* allows bulk buys and smoother planning, but needs its own UI, decay rules for live plants (or it becomes a free buffer) and more save/migration work.
- Pots and compost are not items either: they're charged as a cost when you pot on.

**Seasonal effects on growth (emergent, no season scalar):** seasons change the *conditions*, and the existing needs model turns those into growth. There is no per-season growth multiplier.
- A `ClimateSettings` SO holds yearly curves: daylight (light level), outside temperature and drying rate. Winter lowers light and temperature, summer raises temperature and drying.
- Temperature becomes a third need alongside water and light, and the weakest need still sets growth, as it does now.
- Why not a scalar: it would slow plants in winter even under grow lights on a heated bench, so climate upgrades would stop mattering. Emergent growth keeps every upgrade meaningful and lets players see *why* a tray is slow from its bubble or plant status.
- Control: designers tune the curves, not a hidden multiplier, plus the global `GrowthTimeScale`. The species editor (M6) previews grow time per season with and without heating and grow lights, so balance stays predictable.
- Humidity is a bonus multiplier for Monstera and Orchid, not a full need **(cut-able)**.
- **Optional, not planned: winter dormancy.** A small per-species growth penalty in short-day months (e.g. −10 to 20% for Monstera and Snake Plant, none for Pothos) that heat and grow lights can't fully remove. Add it as a per-species curve only if playtests show winter is too easy.

**Example unit economics, Pothos to supermarket (guess):** sells at £3.00 per 12 cm pot. From a cutting: pot and compost £0.55, water £0.05, heat share £0.20 in summer to £1.20 in winter, overhead and labour share £1.65. Net ≈ 18% in summer (£0.55), a loss in a cold winter. Bought as a plug (+£0.90) it only pays at independent or direct prices. That gap is what makes insulation and timing matter.

---

## 6b. Recovery economy and events

Small, fiction-tied sources of free plants and cash, so a player who's short of money always has a way back without a reset. No loot boxes or random reward chests: every freebie comes from a believable situation.

### Mother stock never dies
- Once a plant is mature enough to produce cuttings (mother stock), it can't die. In bad health (dry, cold or overheated for a few days) it becomes **Stressed**: it stops producing cuttings, any cuttings it was holding are lost, and a bubble shows the problem. About a week of good care **(guess)** brings it back.
- The starter kit includes a Pothos mother, so every nursery has a free trickle of cuttings. That's the floor of the economy.
- A mother can be sold for cash, which is the only way to lose one.

### Weekly market visit
- Every Saturday the local market lets you sell up to 6 plants **(guess)** from your benches at independent-shop prices, with no upgrade needed. It's guaranteed income for a struggling nursery.
- Once the **plant shop** is open, the market visit stays available as an extra outlet.
- The market is also where community swaps surface (below).

### Events
Events are a range of good and bad situations the player can take advantage of or work around. Each one is a ScriptableObject (`EventDefinition`), so designers add new ones with no code.

| Event | Type | What happens | Time to respond |
|---|---|---|---|
| **Office lease ending** | Free plants | An office is clearing out: claim a tray of mature Snake Plants or Peace Lilies, some under-watered (1★ until nursed back). | 4 weeks |
| **Customer moving abroad** | Free plants | A regular can't take their big Monstera: claim it as a free mother plant. | 2 weeks |
| **Break-up donation** | Free plants | Someone is giving away their ex's plants: a mixed tray of 2 to 3 species, random condition. | 2 weeks |
| **Supermarket dumpster find** | Free plants | Discarded, wilted orchids. Free, but they start Stressed and at 1★; nursing them back is very profitable. | 1 week |
| **Plant rescue** | Free plants | A house clearance has neglected plants. Free, slow to recover, and they boost direct-sale reputation when sold. | 2 weeks |
| **Community plant swap** | Swap | Give a tray (or N plants) of a named species, get a species you don't stock, a mother plant, or (stretch) a variant cutting. | 4 weeks |
| **Garden centre clearance** | Discount | Plugs at 50% while the offer lasts. | 4 weeks |
| **Local press feature** | Boost | Accept to schedule an article: shop footfall ×2 for 2 weeks from acceptance, so time it for when the shop is stocked. | 4 weeks to accept |
| **Big one-off order** | Opportunity | A wedding or office fit-out wants N plants of a species by a date. Good money, and a reputation hit if accepted and missed. | 1 week to accept |
| **Energy price spike** | Bad | Energy +40% for 6 weeks. Answer: insulation, a fixed tariff, or moving tender plants together. | Warning only |
| **Frost warning** | Bad | Outside temperature drops for 3 days. Unheated zones chill. | Warning only |
| **Heatwave** | Bad | Faster drying and overheating for a week. Shading and irrigation matter. | Warning only |
| **Boiler breakdown** | Bad | Pay a repair now, or lose heating for 2 weeks. | 1 week to decide |
| **Contract cut** | Bad | A supermarket shortens a contract; a sudden glut to sell elsewhere. | Warning only |

**Rules:**
- **Claiming needs space.** Free plants go straight into empty bench slots (no inventory), so a full nursery has to make room or miss out. A partial claim fills what fits.
- **Timeouts** are in weeks, not days, so there's time to react even at 3x (a week is ~21 s at 1x, ~7 s at 3x). They still encourage the player to keep on top of the stack; a missed card fades with "Missed". An unanswered boiler breakdown defaults to losing heat.
- **Director:** a seeded `EventDirector` in the sim core picks events by weight, season, tier and cooldown, about one every 2 weeks **(guess)**, so with week-long timeouts the stack holds 2 to 3 cards at a time rather than overflowing. It's deterministic for tests and replays.
- **Soft rubber-banding (guess, tunable):** when cash is low and few trays are growing, free-plant events get more likely. When the nursery is rich, bad and opportunity events become more common. It's one weight curve on the director, easy to switch off.
- Telemetry logs events offered, claimed, missed and declined, for balancing.

### Alert stack (UI)
- **Minimal cards:** the stack runs down the right edge of the screen. Each card shows **only an icon** (event type); new cards are added on top, up to ~6 visible with a "+N" tab **(guess)**.
- **Timer ring:** a red outline around the card fills like a radial progress ring as the timeout runs down. Warnings with no timeout have no ring.
- **Needs attention:** when only a third of the timeout is left, the card jiggles once every real-time second (independent of game speed).
- **Tap a card:** a popup opens with the full story and the choices (Claim / Swap / Accept order / Pay repair, and so on), with what each costs and needs, e.g. "needs 2 free bench slots". **The game pauses while the popup is open.**
- **Make a choice:** it applies, the card fills green with a tick, then fades away, and the cards above slide down to close the gap.
- **Cancel:** closes the popup and resumes the game without choosing; the card stays with its timer running.
- **Timeout:** the card fades away and the cards above slide down. An unanswered boiler breakdown defaults to losing heat.
- **Warnings** (price spike, frost, heatwave, contract cut) have a single "Got it" choice that confirms the player has read them.
- Good, bad and opportunity events use distinct icon colours.
- Phone portrait: same stack, smaller icons; it collapses to a badge with a count if it would cover the benches **(guess)**.
- Tray bubbles (section 3) stay for per-tray state. The alert stack is only for nursery-wide events.
- Animations (jiggle, fill, fade, slide) are UI Toolkit transitions/USS, tuned in data, not code.

---

## 7. Upgrades (what to spend money on)

All upgrades are ScriptableObject definitions with costs and effect modifiers, so new ones need no code. Prices are **(guess)**.

| Category | Upgrade | Cost | Effect |
|---|---|---|---|
| **Automation** | Drip irrigation (per bench) | £400 | Waters trays on that bench on schedule; no more taps |
| | Capillary matting benches | £900 | Plants self-water evenly; +quality for thirsty species |
| | Misting system | £1,500 | Humidity bonus for Monstera and Orchid; costs water |
| | Potting machine | £2,500 | Potting on is instant and cheaper per pot |
| **Climate** | Bubble-wrap insulation | £300 | −15% heat loss; slight light loss |
| | Thermal screen | £1,200 | −30% heat loss at night |
| | Efficient boiler | £3,000 | −25% energy per degree |
| | Heat mats (per bench) | £250 | Heat just that bench; cheap warm zone for propagation |
| | Grow lights (per bench) | £600 | Raises winter light; costs energy |
| | Shading and vents | £500 | Prevents summer overheating and drying |
| | Fixed-price energy tariff | Weekly premium | Locks the price for a season |
| **Capacity** | Extra bench | £350 | +slots |
| | Second glasshouse | £6,000 | A second zone with its own climate (e.g. a cool orchid house) |
| **Supply** | Propagation room | £1,800 | Cuttings root faster and fail less |
| | Mother stock plants | per species | Free cuttings every few weeks |
| **Sales** | Van | £2,000 | Adds more local independent buyers |
| | Stock room shelving | £400 | +tray slots in the stock room |
| | Open the plant shop | £3,000 | Unlocks the empty shop room for direct sales |
| | Shop shelves | £500 | +plants on display in the shop |
| | Web advertising | £300/season | Raises shop footfall (more direct sales per day) |
| | Local press and signage | £600 | Permanent small footfall boost |
| | Supermarket account tier | reputation | Bigger, longer contracts |
| **Staff** | Nursery hand | £/week | Waters and pots on one zone automatically |
| | Sales assistant | £/week | Auto-sells to the best channel by your rules |

**Stretch: variants.** Each cutting has a small chance of sporting a variegated variant (Pothos 'Marble Queen', Monstera 'Thai Constellation'). Grow it into mother stock to propagate the line; variants sell for ×4 direct but grow slower. Good fit for the Addressables "content pack" item.

**Stretch: pests.** Fungus gnats on overwatered trays, mealybug on orchids; a weekly inspection action and a biocontrol upgrade.

---

## 7b. Progression: nursery tiers

Tiers work like a real nursery growing up: buyers and suppliers trust you more, and your facilities can handle more demanding plants. Each tier is a checklist of **reputation** with buyers and suppliers plus **facility upgrades**; meeting all of it promotes the nursery. The tier panel always shows the next checklist, so the player has clear goals.

| Tier | Reach it by (guess) | Unlocks | Real-world logic | Pace at 1x (guess) |
|---|---|---|---|---|
| **1. Hobby Grower** | Start | Pothos, Succulents. Weekly market, one local independent buyer. Basic upgrades (benches, heat mats, drip irrigation, insulation). | Anyone can root cuttings and sell at a market. | 0 min |
| **2. Market Grower** | Customer rep 20, Independent rep 20, Supplier rep 10; own **insulation** and **4 benches** | Snake Plant, Yucca, Cactus. **Supermarket contracts.** Van, stock room shelving, thermal screen. | Supermarkets and propagators deal with growers who can supply steadily through winter. | ~1 season (~5 min) |
| **3. Garden Centre Supplier** | Supermarket rep 30, Independent rep 40, Supplier rep 30; own **efficient boiler or thermal screen**, **van**, **stock room shelving** | Peace Lily, ZZ Plant, Monstera. **Plant shop** room, misting system, grow lights, potting machine, staff. | These need reliable minimum night temperatures (13 to 15 °C) and bigger pots; garden centres want regular deliveries. | ~end of year 1 (~18 min) |
| **4. Regional Supplier** | Supermarket rep 60, Independent rep 60, Customer rep 40, Supplier rep 60; own **misting system** and **second glasshouse** (or a dedicated warm, humid zone) | Moth Orchid (from a specialist orchid propagator). Larger supermarket accounts, more event types. Stretch: variants. | Orchid plugs are sold only to growers with humid, climate-controlled houses; orchids need a cool spell, which a second zone allows. | ~mid year 2 (~30 min) |

**Rules:**
- A tier unlocks the *option* to buy a species' plugs, seed or mother stock from the supplier; the player still pays for the first stock.
- Requirements are data: `TierDefinition` SOs with a list of `IRequirement`s (`ReputationAtLeast(track, value)`, `OwnsUpgrade(id)`, `BenchCountAtLeast(n)`, `LifetimeSalesAtLeast(amount)`). New tiers or requirements need no code, each requirement is unit-testable, and the species editor (M6) shows which tier a species belongs to.
- Promotion is celebrated with a popup (pauses, like events) listing what's new.
- Telemetry logs time to each tier, the clearest single balancing signal.
- **Orchid pacing:** reaching tier 4 at ~30 min plus 27 min growing means the first orchid sells at ~1 hour of play. That's the long-term goal, deliberately.

---

## 8. What happens to the M0 to M3 code

| Existing code | Keep / change | Change |
|---|---|---|
| `SimClock`, `SimSpeed`, `SimRunner`, time controls | Keep | Add a debug 20x speed |
| `DayCycle` | Keep | Day length 240 → 3 sim seconds via `EconomySettings` |
| (new) `Calendar` | New | Built on `DayEnded`: weekday, week, season, year, outside temperature; raises `WeekEnded` for the summary and billing |
| `Plant` | Change | Becomes a tray: species + count. Temperature joins water and light in the weakest-need score. Stage meanings become Propagating → Liner → Finished → Overgrown. Ageing after Finished. |
| `GrowthStage` enum | Change | Rename stages as above; potting on gates Liner → Finished |
| `HarvestQuality` (1 to 3 stars) | Keep | Thresholds move to a balance SO (already planned) |
| `ISpeciesDefinition` / `SpeciesDefinition` SO | Change | Grow times authored in days; plants per bench slot at each size; water interval in days; temperature range and chill limit; propagation sources; plug, seed and mother prices; humidity flag; orchid cool-spell rule |
| `GreenhouseGrid`, `Plot`, `PlotCoord` | Change | Plots become bench slots grouped into **zones** with their own heat target, light and upgrades |
| `GreenhouseGrid.Tend` and context tap | Change | Tapping a tray opens its plant status; watering, potting on, taking cuttings, buying and selling are drags onto a tray |
| `Order`, `OrderBoard`, `OrderGenerator` | Change | Become supermarket **contracts** with repeat deliveries and penalties; most logic and tests carry over |
| (new) `SalesChannel` | New | Independent buyer visits and direct-sale demand, with sell-through over time |
| `SeedShop` | Change | Becomes `Supplier`: plugs and seed bought straight into a chosen slot, pots, mother stock |
| `Wallet` | Keep | Add overdraft (auto-repaid), Fresh Start and a weekly ledger for the summary and telemetry |
| (new) `Events` | New | `EventDefinition` SOs, seeded `EventDirector` in the sim core, claim/swap/decline actions, timeouts; `AlertStackView` in UI Toolkit |
| (new) Mother stock state | New | Stressed state that pauses cuttings; can't die |
| `Reputation` | Change | Four tracks (supermarket, independent, customer, supplier); new `NurseryTier` with `TierDefinition` SOs and `IRequirement` checks |
| (new) `Climate` / `EnergyMarket` | New | Outside temperature curve, energy price walk, heating cost per zone |
| (new) `Upgrades` | New | Upgrade SOs with modifiers applied through small interfaces (heat loss, auto-water, etc.) |
| `Pricing`, `EconomySettings` | Change | Channel multipliers, overheads, `GrowthTimeScale` |
| UI Toolkit HUD, responsive layout, shop view | Keep | Add calendar, weekly summary card, contract board (from order cards), channel panel, upgrades shop |
| Editor: icon renderer, shared palette import | Keep | Re-run on the new models |
| Tests (~130) | Mostly keep | Clock, needs and economy tests stand; species content tests and order tests update with the rename |

---

## 9. Milestones

| # | Milestone | Est. | Deliverable | Unity skills it shows |
|---|---|---|---|---|
| M0 to M3 | Done | ~3.5 wk | Project, CI, sim clock, needs and quality, grid, wallet, orders, UI Toolkit HUD | (see v0.2) |
| **M4** | Nursery core rework | 1.5 wk | Calendar and seasons, 3-second days, trays, temperature need, nine species retuned with new models, propagation sources (plug, cutting, seed), potting on, supermarket contracts, one independent buyer | Refactoring a live codebase under tests, data-driven content migration, asset integration |
| **M5** | Costs and spending | 1.75 wk | Energy market and heating bill, weekly summary, overheads, weekly market, stock room, plant shop room with web advertising, reputation tracks and nursery tiers with species unlocks, events with the alert stack (~10 events), mother stock stress, stock ageing, first ~10 upgrades (irrigation, insulation, benches, heat mats, grow lights, van, stall, hand) | Systemic interaction between modules, SO-driven modifiers, UI Toolkit panels |
| **M6** | Save, tooling, telemetry | 1 wk | Versioned JSON save/load with autosave each week; species editor with grow-time and unit-economics preview; runtime debug panel; telemetry (weekly P&L) and chart window; CI builds | Serialization and migration, `EditorWindow`, custom inspectors, telemetry, build pipeline |
| **M7** | Performance and polish | 1 wk | 500+ plant (~100 tray) stress scene profiled on desktop and Android; juice (tweens, particles, audio); Windows build and APK; gameplay video; README with architecture diagram | Profiling, GPU instancing, mobile builds, presentation |
| Stretch | Extras | as time allows | Variants as an Addressables pack, pests, second glasshouse, staff sales assistant, online orders with delivery, Steamworks achievements | Addressables, content packs, Steam integration |

**Remaining:** ~5.25 weeks **(guess)**. **Cut order if short:** stretch items, events beyond the first 6, then staff, then humidity, then shop upgrades beyond opening it and advertising. Keep save, tooling, telemetry and tests; those are what reviewers look at.

**Out of scope:** multiplayer, procedural layout, character controller, monetization, iOS, store releases.

---

## 10. Art plan

The Quaternius crop models don't fit houseplants. Research found one strong CC0 source that covers seven of the nine species, and no CC0 low-poly match yet for the orchid or peace lily (to be kitbashed).

| Source | Licence | Covers | Use |
|---|---|---|---|
| **[House Plants set](https://poly.pizza/bundle/House-Plants-set-Kpj32c7VmF)** by Isa Lousberg on Poly Pizza (113 models) | CC0 | **Pothos** (small/medium/large + vines), **Monstera** (small/large), **Sansevieria / snake plant** (small/plant), **ZZ Plant** (small/plant), **Yucca** (plant/large), **Succulents** (green, pink, succulent pot), **Cacti** (cactus, cactus A, cactus pot, small cacti pot), **pots S/M/L in four styles, saucers, stacked pots, watering can, hand shovel** | Main style. Small/medium/large map straight onto Liner/Finished/Overgrown. Species with only two sizes (ZZ, Yucca, Monstera) use a scaled-down small model for the liner stage; succulent and cactus variants add visual variety within a tray. Pots double as the pot-on visual. |
| [Kenney Furniture Kit](https://kenney.nl/assets/furniture-kit) | CC0 | Tables, shelves, crates | Benches, stock room racks and shop shelves |
| Primitives in Unity | — | Glasshouse shell, heat mats, drip lines, misting pipes | Upgrade visuals |

**Gap: Moth Orchid and Peace Lily.** Searches turned up only paid models (CGTrader, Blender Market) or individual Sketchfab uploads with mixed licences and styles. Options:
1. **Kitbash in Blender** from the House Plants set (**chosen**): peace lily = re-shaped broad leaves from the ZZ/Monstera set plus a white spathe; orchid = 2 to 3 broad leaves, a stake and a spike of simple flower meshes, in the same flat-colour style. About half a day each **(guess)**, and it fits the "integrating and adapting third-party assets" point.
2. **Swap species** for ones the set already has, e.g. ZZ plant (slow, drought-tolerant) and Yucca, and keep orchid and peace lily as later content.
3. **Sketchfab CC-BY** models with attribution, if one matches the style (needs checking one by one).

Also checked: [Alestes House Plants pack](https://alestes.itch.io/houseplantpack) (Unity package, 9 species with 3 growth levels, hand-painted textures; licence and price not shown on the page, no orchid or peace lily) and [POLYGROVE free sample](https://forums.unrealengine.com/t/polygrove-low-poly-potted-plants-free-sample-5-plants/2744494) (aloe, cactus, bamboo, ficus, spider plant; Fab licence). Neither is a better fit.

**Look:** remap the set to the shared palette materials (the existing import preset and `SharedPaletteMaterials` tool), soft URP lighting, a glasshouse shell from primitives, plant icons rendered by the existing `SpeciesIconRenderer`. Seasonal mood from light colour and a frost overlay on the glass in winter. **(guess: the set's style matches Quaternius/Kenney closely enough; verify in-engine during M4.)**

---

## 11. Answered questions
1. **2D or 3D:** 3D low-poly.
2. **Target roles:** Mythwright Senior Engineer first; kept relevant for indie and mobile Unity roles.
3. **Art:** free asset packs, chosen for a consistent look.
4. **Theme (v0.3):** commercial houseplant nursery with nine species (five from the reference table, plus ZZ Plant, Yucca, Succulent pot and Cactus from the art set), three sales channels, energy costs, plugs vs. mother stock; variants as a stretch goal.
5. **Orchid and peace lily art:** kitbash them in Blender from the CC0 House Plants set.
6. **Time scale:** 3 seconds per game day at 1x (orchid ~27 min for 18 months).
7. **Trays:** batches per bench slot; each species fills a slot with a different number of plants.
8. **Inventory:** none. Plugs (instant), seed and cuttings go straight into an empty bench slot; mother stock holds ready cuttings for ~2 weeks.
9. **Goals and failure:** sandbox with nursery tiers and no time limit; going bust offers a Fresh Start in the same save instead of a game over.
10. **Mother stock:** once mature enough to give cuttings it can't die; neglect makes it Stressed, which pauses cuttings until it recovers.
11. **Events:** good and bad nursery events (free plants, swaps, discounts, price spikes) in a timed alert stack on the right; a weekly market visit gives guaranteed small sales.
12. **Progression:** four tiers earned by reputation with buyers and suppliers plus facility upgrades; species unlock in groups (Pothos and Succulents / Snake Plant, Yucca, Cactus / Peace Lily, ZZ, Monstera / Orchid). Supermarket contracts unlock at tier 2 (Market Grower).

## 12. Open questions
None right now.
