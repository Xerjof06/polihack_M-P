🏠 homie
Transformăm căutarea unei locuințe din zeci de tab-uri deschise într-o singură conversație.
homie este o platformă imobiliară cu un agent AI integrat — Vecinu' — gândit ca un prieten care cunoaște piața și îți arată adevărul despre fiecare locuință, fie că vrei să închiriezi sau să cumperi.
🎯 Problema
55,9% dintre cei care caută o locuință în România nu găsesc în rezultate ce își doresc (Sursa: Storia & OLX Imobiliare, 2026).
￼ Filtrele clasice sunt rigide și nu înțeleg preferințele reale de stil de viață.
￼ Costurile ascunse (întreținere iarna, prețuri umflate față de zona respectivă) sunt greu de depistat.
￼ Agențiile și proprietarii pierd timp cu apeluri de la clienți necalificați.
✨ Soluția: Asistentul AI Vecinu'
homie îmbină explorarea clasică a anunțurilor cu inteligența conversațională a lui Vecinu':
￼ 🔍 Explorare curată & Favorite: Anunțuri de închiriere și cumpărare, filtre esențiale și detalii clare, fără zgomot.
￼ 💬 Căutare conversațională AI: Descrii în limbaj natural ce cauți (zonă, buget, stil de viață), iar Vecinu' filtrează piața și îți recomandă opțiunile potrivite direct în chat.
￼ 📸 Căutare vizuală AI (după poză): Încarci o imagine cu stilul de apartament care îți place, iar platforma îți găsește locuințe similare, strict în bugetul tău.
￼ ⚖️ Preț Corect & Cost Real (Fair-Price): Comparație între apartamente, estimarea costurilor reale (inclusiv cheltuielile de iarnă), detectarea capcanelor și o țintă concretă de negociere.
￼ 🏦 Calcul rată bancară direct în chat: Vecinu' calculează determinist (fără halucinații) rata lunară orientativă pe baza prețului și avansului tău și facilitează conectarea cu brokeri de credite.
￼ 🤝 Lead-uri pre-calificate pentru agenții: Rezumat generat de AI cu bugetul, preferințele și potrivirea clientului, plus eticheta de încredere „Preț Verificat homie”.

## 🛠️ Tech Stack
| Strat | Tehnologii utilizate |
| :--- | :--- |
| **Frontend (`web/`)** | Angular 22 (Standalone Components, `OnPush`, native Signals), TypeScript, ITCSS, Node.js 24+, pnpm |
| **AI & Agent-Native Layer** | `@copilotkit/angular` (`HttpAgent`), AG-UI (SSE Streaming, Bidirectional Shared State, Frontend Tools, HITL), A2UI (Generative UI declarativ), OpenAI API (Tool Calling & Vision — opțional, cu fallback determinist) |
| **Backend (`api/`)** | .NET 10 (`10.0.403`), C#, ASP.NET Core Web API, Clean Architecture (Domain, Application, Infrastructure, Api), Entity Framework Core |
| **Bază de date (`db`)** | PostgreSQL 16 (migrări automate EF Core + seeding) |
| **Infrastructură & DevOps** | Docker, Docker Compose, GitHub workflows |
| **Testare & Calitate Cod** | xUnit (.NET Domain/Application/API tests), Vitest (Angular), ESLint, Stylelint, Prettier, EditorConfig, Gitleaks, scripturi de verificare contracte & structură (Node.js `.mjs`, PowerShell / Bash) |
🚀 Instalare și Rulare Locală
🗺️ Roadmap (Îmbunătățiri viitoare)
￼ [ ] AI Interior Staging: Simulare de renovare și estimare de costuri direct pe pozele apartamentului.
￼ [ ] Asistent vocal & Profil persistent: Căutare vocală cu Vecinu' și memorarea preferințelor utilizatorului în timp.
￼ [ ] Analiză externă prin link: Evaluare instantă pentru orice anunț de pe OLX sau Storia.
￼ [ ] Alerte instant (WhatsApp / Email): Notificări în timp real când apare un apartament care bifează toate criteriile.
👥 Echipa
￼ Alexandru Neamțiu
￼ Luca Blaga
￼ Mihai Senescu
￼ Emilia Ciurariu
Construit cu pasiune în cadrul hackathonului.c