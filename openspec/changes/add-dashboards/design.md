# Design

## Context

v1.2 has a principal's dashboard with class- and year-wise admission counts and fee collection, both with charts. The principal uses an institution administrator login.

## Goals / Non-Goals

**Goals:**

- Each figure can be traced to the report behind it.
- The dashboard opens within 2 seconds for a large institution.

**Non-Goals:**

- Custom dashboard design and comparison between institutions.

## Decisions

### 1. Figures come from the report queries

Dashboards and reports share the same queries, so the numbers can never disagree.

### 2. Short caching

Heavy totals are kept for up to 10 minutes for each institution and show the time they were calculated. Cache keys include the institution so that data cannot mix.

### 3. Cards follow modules

A card appears only when its module is on for the institution and allowed for the user.

## Risks / Trade-offs

- [Slow totals in large institutions] → Caching and indexes, tested with 10,000 students.
- [Platform admin sees private data] → Platform queries return counts only, checked by a test.
