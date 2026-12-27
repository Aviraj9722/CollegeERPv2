# Spec Delta

## Purpose

Tracks the equipment and materials in every lab, including breakage, repair and disposal.

## ADDED Requirements

### Requirement: Labs
Institution administrators SHALL be able to add labs of any kind with a room, capacity and staff member in charge.

#### Scenario: Computer lab
- **WHEN** an administrator adds a computer lab with 40 seats and an in-charge
- **THEN** it can be chosen for items and sessions

### Requirement: Equipment
Staff with the Labs module SHALL be able to record each piece of equipment with a unique asset number and a status of working, under repair, or disposed.

#### Scenario: Sent for repair
- **WHEN** staff mark a microscope as under repair
- **THEN** it is no longer counted as working
- **AND** its history shows the date and reason

#### Scenario: Disposed equipment
- **WHEN** staff dispose of an item with a reason
- **THEN** it stays in the history and is not counted in stock

### Requirement: Consumable stock
The system SHALL keep the stock of consumables through received, used and adjusted entries, and SHALL warn when stock falls below the minimum.

#### Scenario: Low stock
- **WHEN** the minimum is 5 litres and use brings stock to 4 litres
- **THEN** the item appears in the low stock list

#### Scenario: More than available
- **WHEN** staff record use of 10 where 4 are in stock
- **THEN** the system refuses and shows the balance

### Requirement: Breakage
Staff SHALL be able to record breakage, and charge a cost to a student's fee account where the institution decides to.

#### Scenario: Breakage charged
- **WHEN** staff record a broken beaker for a student with a cost of 150
- **THEN** the charge appears on the student's fee account
- **AND** stock is reduced

#### Scenario: Breakage not charged
- **WHEN** staff record normal wear without a student
- **THEN** stock is reduced and no charge is made

### Requirement: Lab reports
The system SHALL provide a stock register, a repair list, a breakage list and lab usage, with export to Excel and PDF.

#### Scenario: Stock register
- **WHEN** staff open the register for one lab and month
- **THEN** each item shows opening stock, received, used and closing stock
