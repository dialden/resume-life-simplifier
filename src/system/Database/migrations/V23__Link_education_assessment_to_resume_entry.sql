ALTER TABLE applications
    ADD COLUMN education_evidence_entry integer NULL CHECK (education_evidence_entry >= 0);