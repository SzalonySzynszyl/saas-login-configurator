# SaaS Login Configurator

Zadanie rekrutacyjne polegające na zaprojektowaniu i zaimplementowaniu modułu konfiguracji logowania dla aplikacji SaaS z rozdzieleniem na **Host** i **Tenant**.

## Założenie problemu

System działa w modelu multi-tenant:

- istnieje **Host** (właściciel platformy),
- istnieje wielu **Tenantów**,
- każdy tenant posiada własnych użytkowników i administratorów,
- Host narzuca globalne ograniczenia bezpieczeństwa,
- Tenant może konfigurować logowanie tylko w granicach wyznaczonych przez Hosta.

Celem rozwiązania było skupienie się przede wszystkim na:

- czytelnej architekturze,
- rozdzieleniu odpowiedzialności Host / Tenant,
- sensownym modelu domenowym,
- egzekwowaniu ograniczeń bezpieczeństwa,
- przygotowaniu rozwiązania pod dalszą rozbudowę.

---

## Technologie

- **.NET 8**
- **Blazor Server**
- **EF Core**
- **ASP.NET Core Identity**
- **SQLite**

---

## Uruchomienie

W katalogu solution:

```powershell
dotnet build
dotnet run --project .\SaaSLoginConfigurator.Web

## Domyślny adres aplikacji:

http://localhost:5057
Konta testowe
HostAdmin

login: host@local

hasło: Host123!

TenantAdmin

login: tenantadmin@acme.local

hasło: Tenant123!

## Zakres zrealizowany
### 1. Rozdzielenie Host / Tenant

W rozwiązaniu rozdzieliłem odpowiedzialności na dwa poziomy:

HostAdmin

zarządza globalną polityką logowania,

definiuje ograniczenia obowiązujące wszystkich tenantów,

działa w kontekście Hosta.

TenantAdmin

zarządza konfiguracją logowania wyłącznie dla własnego tenanta,

nie może przekroczyć ograniczeń narzuconych przez Hosta,

działa w kontekście konkretnego tenanta.

Dostęp jest ograniczony zarówno:

na poziomie UI,

jak i po stronie serwisów aplikacyjnych.

### 2. Model domenowy

Zastosowałem osobne encje konfiguracyjne:

GlobalLoginPolicy — konfiguracja globalna Hosta,

TenantLoginSettings — konfiguracja logowania pojedynczego tenanta.

Dzięki temu:

konfiguracja Hosta i Tenanta jest jawnie rozdzielona,

model lepiej odzwierciedla domenę,

łatwiej egzekwować reguły biznesowe i ograniczenia.

Dane konfiguracyjne są przechowywane w bazie danych, a nie w appsettings, ponieważ:

konfiguracja jest dynamiczna,

zależy od kontekstu Host / Tenant,

musi być edytowalna z poziomu aplikacji,

w przyszłości może wymagać audytu, wersjonowania lub historii zmian.

### 3. Warstwa Application / Domain

Rozwiązanie zawiera osobne przypadki użycia dla Hosta i Tenanta oraz rozdzielone serwisy aplikacyjne.

Najważniejsze elementy:

osobny serwis dla konfiguracji globalnej Hosta,

osobny serwis dla konfiguracji tenantowej,

walidacja naruszeń polityki Hosta,

scalanie polityki globalnej z ustawieniami tenantowymi,

wyliczanie efektywnej konfiguracji.

Najważniejsza decyzja projektowa była taka, aby:

Host nie ustawiał tenantowi gotowych wartości,

tylko definiował widełki / ograniczenia bezpieczeństwa,

a Tenant mógł wyłącznie poruszać się w tych granicach lub zaostrzać politykę.

Przykładowo:

jeśli Host wymaga minimalnej długości hasła >= 10,

Tenant może ustawić 10 albo 12,

ale nie może ustawić 8.

### 4. UI

Zaimplementowano dwa niezależne obszary administracyjne:

Host Settings

Panel Hosta pozwala na zarządzanie globalną polityką logowania, m.in.:

czy tenant może wyłączyć local login,

czy tenant może używać Google / Microsoft login,

minimalna długość hasła,

maksymalna liczba nieudanych prób logowania,

obowiązkowa cyfra,

obowiązkowy znak specjalny,

maksymalna liczba zewnętrznych providerów.

Tenant Settings

Panel Tenanta pozwala na konfigurację logowania tylko dla własnego tenanta.

W UI tenant widzi:

które pola są zależne od polityki Hosta,

które ograniczenia są narzucone globalnie,

które ustawienia są zablokowane,

komunikaty walidacyjne przy próbie zapisu.

### 5. Egzekwowanie polityki Host → Tenant

Tenant nie może:

osłabić polityki poniżej poziomu bezpieczeństwa ustalonego przez Hosta,

włączyć providerów zablokowanych globalnie,

przekroczyć limitu providerów zewnętrznych,

wyłączyć obowiązkowych wymagań, jeśli zostały narzucone przez Hosta.

Walidacja jest wykonywana po stronie backendu, a nie tylko w UI, dzięki czemu reguł nie da się ominąć przez samą manipulację formularzem.

### 6. Reakcja na zmianę polityki Hosta

Po zaostrzeniu polityki globalnej przez Hosta ustawienia tenantów są normalizowane do stanu zgodnego z nową polityką.

To była świadoma decyzja projektowa.

Alternatywą byłoby pozostawienie niezgodnych danych i blokowanie ich dopiero przy następnym zapisie, ale uznałem, że:

utrzymywanie spójnych danych w bazie jest bezpieczniejsze,

zachowanie systemu jest wtedy bardziej przewidywalne,

upraszcza to dalsze wykorzystanie efektywnej konfiguracji.

Architektura rozwiązania
SaaSLoginConfigurator.Domain

Warstwa domenowa zawierająca:

encje,

reguły biznesowe,

logikę dotyczącą polityki logowania.

SaaSLoginConfigurator.Application

Warstwa przypadków użycia:

komendy,

DTO,

kontrakty / interfejsy,

logika aplikacyjna rozdzielona na Host i Tenant.

SaaSLoginConfigurator.Infrastructure

Warstwa infrastruktury:

EF Core,

persistence,

Identity,

integracja z bazą danych.

SaaSLoginConfigurator.Web

Warstwa prezentacji:

komponenty Blazor,

strony administracyjne,

UI dla Hosta i Tenanta,

połączenie interfejsu z serwisami aplikacyjnymi.

Najważniejsze decyzje projektowe
Dlaczego osobne encje zamiast jednego wspólnego settings?

Ponieważ Host i Tenant mają różne odpowiedzialności i różny zakres decyzyjności. Wspólny model utrudniałby egzekwowanie zasad i zacierał granicę pomiędzy globalną polityką a konfiguracją tenantową.

Dlaczego dane są w bazie, a nie w appsettings?

Bo konfiguracja:

jest dynamiczna,

jest wielotenantowa,

ma być edytowalna z poziomu aplikacji,

i powinna być traktowana jak dane biznesowe, a nie statyczna konfiguracja środowiska.

Dlaczego walidacja jest po stronie backendu?

UI może zostać ominięte. Krytyczne zasady bezpieczeństwa powinny być egzekwowane po stronie serwisów aplikacyjnych / backendu.

Dlaczego dodałem normalizację tenantów po zmianie polityki Hosta?

Samo blokowanie kolejnego zapisu nie rozwiązuje problemu, jeśli tenant ma już w bazie stan sprzeczny z nową polityką globalną. Normalizacja utrzymuje spójność danych i upraszcza dalsze przetwarzanie konfiguracji.

Kompromisy i ograniczenia

Z uwagi na czas skupiłem się na tym, co uznałem za najważniejsze z perspektywy zadania:

poprawnym rozdzieleniu Host / Tenant,

architekturze,

modelu domenowym,

walidacji polityk,

i przygotowaniu rozwiązania pod dalszą rozbudowę.

Elementy, które potraktowałbym jako kolejny krok lub rozszerzenie:

pełne spięcie polityki z rejestracją użytkownika,

pełne spięcie polityki z zmianą hasła,

lista tenantów w panelu Hosta,

podgląd efektywnej konfiguracji wybranego tenanta,

testy integracyjne dla kluczowych scenariuszy bezpieczeństwa,

cache efektywnej konfiguracji per tenant,

audit log zmian polityk,

bardziej rozbudowane scenariusze produkcyjne dla zewnętrznych providerów.

Co zrobiłbym dalej w wersji produkcyjnej

Dodał pełne, end-to-end spięcie polityki z:

rejestracją,

zmianą hasła,

logowaniem lokalnym,

zewnętrznymi providerami.

Dodał testy integracyjne dla scenariuszy:

Host vs Tenant,

naruszenie polityki globalnej,

zmiana polityki Hosta i wpływ na tenantów.

Wprowadził auditing:

kto zmienił politykę,

kiedy,

jakie były poprzednie wartości.

Rozszerzył panel Hosta o:

listę tenantów,

filtrowanie,

podgląd efektywnej konfiguracji wybranego tenanta.

Dodał cache efektywnej konfiguracji per tenant, aby ograniczyć koszt wielokrotnego wyliczania tej samej polityki.

Uporządkowałbym jeszcze bardziej logikę policy enforcement w kierunku osobnego, dedykowanego „policy engine”.