# Design

## Context

This module is new and was not in v1.2. A lab assistant is a Staff user with the Labs module. It comes after the trial because no other module depends on it.

## Goals / Non-Goals

**Goals:**

- One module that suits physics, chemistry, biology, computer and language labs.

**Non-Goals:**

- Purchase orders, automatic timetables, and experiment records or marks. Practical marks belong to results.

## Decisions

### 1. Equipment and consumables behave differently

A microscope is tracked as a single item with a history. Acid or paper is tracked by quantity. Both share the lab and category.

### 2. Stock changes through entries only

Received, used, broken and adjusted stock are entries, and the balance is their total. This shows how a balance came about.

### 3. Batches are reused

Lab sessions refer to the batches made for attendance, so student lists are kept in one place.

### 4. Breakage charges go to the fee account

As with library fines, the lab does not take money.

## Data Model

| Table | Key columns |
| --- | --- |
| labs | name, kind, room, capacity, in_charge_id |
| lab_items | lab_id, name, kind (equipment, consumable), unit, minimum_stock |
| lab_equipment_units | item_id, asset_no, purchase_date, price, status |
| lab_stock_entries | item_id, kind, quantity, date, reason |
| lab_sessions | lab_id, batch_id, subject_id, staff_profile_id, weekday or date, start, end |
| lab_incidents | unit_id or item_id, session_id, enrolment_id, kind, cost, charge_id, status |

## Risks / Trade-offs

- [Opening stock is unknown] → A first count is entered as opening stock, with corrections allowed as adjustments.
- [Hazardous chemicals need legal registers] → The stock register helps, but institutions must check their own legal duties.
