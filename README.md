<p align="center">
<a href="#what-you-can-open"><picture><source media="(max-width: 768px)" srcset="./readme/m-computer.svg"><img src="./readme/computer.svg" width="100%" alt="NZFTC staff system: an old beige computer on an office desk starts up. Someone tries five passwords from sticky notes, gets locked out for 30 seconds, finds the right password under the keyboard and signs in. Press to see what the system does."></picture></a>
</p>

A Windows app for looking after staff: pay, leave, expenses, training, holidays and complaints. It was made for a course project, for a pretend company called the New Zealand Finance and Trade Company.

## What you can open

**Press a button** to open its window.

<!-- windows: written by scripts/readme.mjs -->
<details>
<summary><picture><img src="./readme/lock-button.svg" height="66" align="middle" alt="Sign in: Five tries, then you wait"></picture></summary>
<br>

<picture><img src="./readme/lock.svg" width="560" alt="Sign in. Five tries. Then wait 30 seconds. Caps Lock warning. Scrambled passwords."></picture>

Passwords are hashed with BCrypt, so nobody can read them in the database. The lockout is in [`LoginThrottle.cs`](NZFTC_EmployeeSystem/NZFTC_EmployeeSystem/LoginThrottle.cs).

</details>

<details>
<summary><picture><img src="./readme/pay-button.svg" height="66" align="middle" alt="Payroll: A payslip every week"></picture></summary>
<br>

<picture><img src="./readme/pay.svg" width="560" alt="Payroll. One for every week. Works out the tax. Click for details. Makes a spreadsheet."></picture>

Admins make payslips and can see everyone's. Everyone else only sees their own, under My Pay.

</details>

<details>
<summary><picture><img src="./readme/leave-button.svg" height="66" align="middle" alt="Leave: Ask for time off"></picture></summary>
<br>

<picture><img src="./readme/leave.svg" width="560" alt="Leave. Annual, sick, unpaid. Admin says yes or no. Takes off the days. See your requests."></picture>

New staff start with 20 days of annual leave and 10 sick days. Weekends and public holidays don't use any up.

</details>

<details>
<summary><picture><img src="./readme/training-button.svg" height="66" align="middle" alt="Training: Fire safety, first aid and more"></picture></summary>
<br>

<picture><img src="./readme/training.svg" width="560" alt="Training. Eight kinds to pick. Mark it as started. Trainer signs it off. Save your records."></picture>

Admins and workplace trainers give people training and sign it off. Staff see theirs under My Training.

</details>

<details>
<summary><picture><img src="./readme/staff-button.svg" height="66" align="middle" alt="Staff: Everyone who works here"></picture></summary>
<br>

<picture><img src="./readme/staff.svg" width="560" alt="Staff. Add and edit people. Sort by department. Photo or animal pic. Makes a spreadsheet."></picture>

Only admins can add and edit people. The animals are a bee, a frog, a hamster and a panda. A department can't be deleted while people are still in it.

</details>

<details>
<summary><picture><img src="./readme/holidays-button.svg" height="66" align="middle" alt="Holidays: Matariki, ANZAC Day and more"></picture></summary>
<br>

<picture><img src="./readme/holidays.svg" width="560" alt="Holidays. NZ public holidays. Local anniversaries. Add your own. Repeat every year."></picture>

Staff can go straight from a holiday to the leave form.

</details>

<details>
<summary><picture><img src="./readme/forms-button.svg" height="66" align="middle" alt="Complaints: Say what went wrong"></picture></summary>
<br>

<picture><img src="./readme/forms.svg" width="560" alt="Complaints. Ten kinds to pick. Say when it happened. Admin writes back. Watch it get sorted."></picture>

The app calls these grievances. They go from open, to in progress, to closed.

</details>
<!-- end of windows -->

There's more in the menu once you sign in:

- **Calendar** shows who's away and which days are public holidays
- **People** is everyone's job, email and phone number
- **News** is posts from the admins. The newest go on the dashboard
- **Expenses** is for claiming back money, with a photo or PDF of the receipt
- **Reports** has a year of pay, leave, expenses and training in charts
- **Activity Log** keeps track of who changed what
- **Backups** has a copy of the database from each day, and can go back to one

The bell at the top opens your notifications. Click one to go straight to the request it's about, or use the cog to pick what you hear about. It also reminds you about holidays and leave coming up, and requests that have waited too long.

Press Ctrl+K to search for a page, a person or a news post.

## Who can open what

| | Staff | Trainer | Admin |
|---|:---:|:---:|:---:|
| Their own pay, leave and complaints | Yes | | Yes |
| Calendar, people, news and their own expenses | Yes | Yes | Yes |
| Changing their own password | Yes | Yes | Yes |
| Their own training | Yes | | |
| Holidays | See them | See them | Add and delete |
| Staff details and training sign off | | Yes | Yes |
| Adding and editing staff, and what they earn | | | Yes |
| Departments | | Yes | Yes |
| Everyone's pay, leave, expenses and complaints | | | Yes |
| Posting news, reports, backups and the activity log | | | Yes |

## Try it

You need Windows, Visual Studio 2022 and .NET 9.

1. Open `NZFTC_EmployeeSystem/NZFTC_EmployeeSystem.sln`
2. Press Start. The database is made the first time it runs
3. Sign in with one of these

| User name | Password | You are |
|---|---|---|
| `admin` | `admin123` | An admin |
| `trainer` | `password123` | A workplace trainer |

To go back to the starting data, delete `employee.db` from the project folder, `company-info.json` if you changed the contact page, and the `Receipts` and `Backups` folders if they're there. If something breaks, the details are in `%LOCALAPPDATA%\NZFTC\error.log`.

## Working on it

It's C# and WPF, with a SQLite database through Entity Framework.

- Run the tests with `dotnet test NZFTC_EmployeeSystem/NZFTC_EmployeeSystem.Tests`. GitHub runs them too, and builds the app
- Go through [`CHECKLIST.md`](CHECKLIST.md) before merging anything
- `node scripts/readme.mjs` redraws the pictures on this page

Made by Arl and Bailey.
