-- NodeQuest Supabase (PostgreSQL) Schema + Row Level Security (RLS)
-- Run this in your Supabase Dashboard -> SQL Editor -> New Query.
-- Note: Quoted identifiers ("Projects", "Id", etc.) match EF Core's Npgsql mapping.

create extension if not exists "pgcrypto";

-- 1. Projects
create table if not exists public."Projects" (
    "Id" uuid primary key default gen_random_uuid(),
    "OwnerId" uuid null references auth.users(id) on delete set null,
    "Name" varchar(120) not null,
    "Key" varchar(5) not null unique,
    "Description" varchar(500) not null default '',
    "Deadline" date null,
    "TeamSize" integer not null default 1,
    "HoursPerMemberPerWeek" double precision not null default 40,
    "CreatedAt" timestamptz not null default now()
);

-- 2. TaskNodes
create table if not exists public."TaskNodes" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null references public."Projects"("Id") on delete cascade,
    "Key" varchar(20) not null,
    "Title" varchar(120) not null,
    "Description" varchar(1000) not null default '',
    "Category" integer not null default 8,
    "EstimateHours" double precision not null default 0,
    "Status" integer not null default 0,
    "IsBaseline" boolean not null default false,
    "PositionX" double precision not null default 0,
    "PositionY" double precision not null default 0,
    "CreatedAt" timestamptz not null default now(),
    "CompletedAt" timestamptz null,
    constraint "UX_TaskNodes_Project_Key" unique ("ProjectId", "Key")
);

-- 3. NodeConnections
create table if not exists public."NodeConnections" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null references public."Projects"("Id") on delete cascade,
    "FromNodeId" uuid not null references public."TaskNodes"("Id") on delete cascade,
    "ToNodeId" uuid not null references public."TaskNodes"("Id") on delete cascade,
    constraint "UX_NodeConnections_From_To" unique ("FromNodeId", "ToNodeId")
);

-- 4. ScopeBaselines
create table if not exists public."ScopeBaselines" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null references public."Projects"("Id") on delete cascade,
    "LockedAt" timestamptz not null default now(),
    "TotalBaselineHours" double precision not null default 0,
    "TaskCount" integer not null default 0
);

-- 5. ScopeSettings
create table if not exists public."ScopeSettings" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null unique references public."Projects"("Id") on delete cascade,
    "WarningThresholdPercent" double precision not null default 10,
    "CriticalThresholdPercent" double precision not null default 25,
    "BufferPercent" double precision not null default 15
);

-- 6. GitIntegrations
create table if not exists public."GitIntegrations" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null unique references public."Projects"("Id") on delete cascade,
    "Repository" varchar(200) not null default '',
    "WebhookSecretHash" varchar(200) not null default ''
);

-- 7. CommitEvents
create table if not exists public."CommitEvents" (
    "Id" uuid primary key default gen_random_uuid(),
    "ProjectId" uuid not null references public."Projects"("Id") on delete cascade,
    "Sha" varchar(64) not null,
    "Message" varchar(500) not null default '',
    "Author" varchar(200) not null default '',
    "ReceivedAt" timestamptz not null default now(),
    "AppliedActionsJson" text not null default '[]',
    constraint "UX_CommitEvents_Project_Sha" unique ("ProjectId", "Sha")
);

-- Enable Row Level Security (RLS) on all tables
alter table public."Projects" enable row level security;
alter table public."TaskNodes" enable row level security;
alter table public."NodeConnections" enable row level security;
alter table public."ScopeBaselines" enable row level security;
alter table public."ScopeSettings" enable row level security;
alter table public."GitIntegrations" enable row level security;
alter table public."CommitEvents" enable row level security;

-- Policies: Authenticated users manage their own projects and child records
create policy "Users manage own projects"
on public."Projects"
for all
to authenticated
using ("OwnerId" = auth.uid() or "OwnerId" is null)
with check ("OwnerId" = auth.uid());

create policy "Users manage own task nodes"
on public."TaskNodes"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));

create policy "Users manage own connections"
on public."NodeConnections"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));

create policy "Users manage own baselines"
on public."ScopeBaselines"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));

create policy "Users manage own scope settings"
on public."ScopeSettings"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));

create policy "Users manage own git integrations"
on public."GitIntegrations"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));

create policy "Users manage own commit events"
on public."CommitEvents"
for all
to authenticated
using (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
))
with check (exists (
    select 1 from public."Projects" p
    where p."Id" = "ProjectId" and (p."OwnerId" = auth.uid() or p."OwnerId" is null)
));
