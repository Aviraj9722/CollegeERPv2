# Tasks

## 1. Student record

- [x] 1.1 Create the student, address, guardian, reservation and education tables with isolation, and verify with the cross-institution test helper
- [x] 1.2 Add encryption, masking and a search hash for identity numbers, and verify that the database holds no readable number
- [x] 1.3 Build the form sections with labels, lists, and extra and hidden fields, and verify with a school setup and a college setup
- [x] 1.4 Build draft and submit, and verify by test that a failed submit keeps entered data
- [x] 1.5 Build photo and signature upload with resizing, and verify size and type limits by test

## 2. Finding students

- [x] 2.1 Build the duplicate warning, and verify that it never reveals another institution's students
- [x] 2.2 Build copy from an earlier student, and verify that the source record is unchanged
- [x] 2.3 Build search, filters and paging, and verify that a list of 10,000 students responds within 2 seconds
- [x] 2.4 Build cancel with a reason, and verify that no delete route exists for submitted students

## 3. Documents

- [x] 3.1 Build private upload with content checks, and verify the disguised-file scenario by test
- [x] 3.2 Build the required document checklist, and verify it by programme and category
- [x] 3.3 Build verify and replace with history, and verify both by test
- [x] 3.4 Write an admission guide for office staff, and verify each step against the running application

## 4. Integration check

- [x] 4.1 Admit one primary school student and one college student from start to finish, and verify that all sections, documents and audit entries are correct

## Workflow follow-up

- Archive this change before starting the next one, so its specs become the baseline.
