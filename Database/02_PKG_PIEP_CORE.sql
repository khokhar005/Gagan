CREATE OR REPLACE PACKAGE PKG_PIEP_CORE AS

    -- 1. Create Loan Proposal & Auto-Route to Respective ED
    PROCEDURE SP_CREATE_LOAN_PROPOSAL(
        p_company_id        IN  NUMBER,
        p_project_name      IN  VARCHAR2,
        p_technology_type   IN  VARCHAR2,
        p_scheme_type       IN  VARCHAR2,
        p_sub_scheme_type   IN  VARCHAR2,
        p_proposal_cost_cr  IN  NUMBER,
        p_amount_sought_cr  IN  NUMBER,
        p_user_id           IN  NUMBER,
        p_ip_address        IN  VARCHAR2,
        p_out_proposal_id   OUT NUMBER,
        p_out_status        OUT VARCHAR2
    );

    -- 2. Dual-Unit Review (EA & Project Unit) + Auto Proposal No. Generation
    PROCEDURE SP_SUBMIT_UNIT_REVIEW(
        p_proposal_id       IN  NUMBER,
        p_unit_type         IN  VARCHAR2, -- 'EA_UNIT' or 'PROJECT_UNIT'
        p_officer_id        IN  NUMBER,
        p_review_status     IN  VARCHAR2, -- 'ACCEPTED', 'REJECTED', 'REVISE'
        p_remarks           IN  VARCHAR2,
        p_ip_address        IN  VARCHAR2,
        p_out_proposal_no   OUT VARCHAR2,
        p_out_message       OUT VARCHAR2
    );

    -- 3. Save WhatsApp-Style Chat Message & Return Saved Record
    PROCEDURE SP_SAVE_CHAT_MESSAGE(
        p_proposal_id       IN  NUMBER,
        p_linked_thread_id  IN  NUMBER,
        p_channel_type      IN  VARCHAR2, -- 'BORROWER_PFC' or 'INTERNAL_PFC'
        p_sender_type       IN  VARCHAR2,
        p_sender_id         IN  NUMBER,
        p_sender_name       IN  VARCHAR2,
        p_message_text      IN  CLOB,
        p_attachment_doc_id IN  NUMBER,
        p_ip_address        IN  VARCHAR2,
        p_out_cursor        OUT SYS_REFCURSOR
    );

    -- 4. Fetch Chat History for a Proposal & Channel
    PROCEDURE SP_GET_CHAT_HISTORY(
        p_proposal_id       IN  NUMBER,
        p_channel_type      IN  VARCHAR2,
        p_out_cursor        OUT SYS_REFCURSOR
    );

    -- 5. Seamless Officer Transfer / Handover
    PROCEDURE SP_TRANSFER_OFFICER_RIGHTS(
        p_proposal_id       IN  NUMBER,
        p_old_officer_id    IN  NUMBER,
        p_new_officer_id    IN  NUMBER,
        p_assigned_role     IN  VARCHAR2,
        p_transferred_by    IN  NUMBER,
        p_remarks           IN  VARCHAR2,
        p_ip_address        IN  VARCHAR2,
        p_out_status        OUT VARCHAR2
    );

    -- 6. Central Project Database: Executive One-Pager (Multi-Cursor)
    PROCEDURE SP_GET_PROJECT_ONE_PAGER(
        p_search_term       IN  VARCHAR2, -- ProposalNo, LoanNo, or Borrower Name
        p_out_summary       OUT SYS_REFCURSOR,
        p_out_officers      OUT SYS_REFCURSOR,
        p_out_documents     OUT SYS_REFCURSOR
    );

END PKG_PIEP_CORE;
/

CREATE OR REPLACE PACKAGE BODY PKG_PIEP_CORE AS

    PROCEDURE SP_CREATE_LOAN_PROPOSAL(
        p_company_id        IN  NUMBER,
        p_project_name      IN  VARCHAR2,
        p_technology_type   IN  VARCHAR2,
        p_scheme_type       IN  VARCHAR2,
        p_sub_scheme_type   IN  VARCHAR2,
        p_proposal_cost_cr  IN  NUMBER,
        p_amount_sought_cr  IN  NUMBER,
        p_user_id           IN  NUMBER,
        p_ip_address        IN  VARCHAR2,
        p_out_proposal_id   OUT NUMBER,
        p_out_status        OUT VARCHAR2
    ) IS
        v_is_online_fasc CHAR(1) := CASE WHEN p_technology_type = 'SOLAR_WIND' THEN 'Y' ELSE 'N' END;
        v_ed_unit        VARCHAR2(20) := CASE WHEN p_technology_type = 'NEW_TECH_BDU' THEN 'BDU' ELSE 'PROJECT' END;
        v_ed_officer_id  NUMBER;
    BEGIN
        INSERT INTO PIEP_LOAN_PROPOSALS (
            COMPANY_ID, PROJECT_NAME, TECHNOLOGY_TYPE, SCHEME_TYPE, SUB_SCHEME_TYPE,
            PROPOSAL_COST_CR, AMOUNT_SOUGHT_CR, IS_ONLINE_FASC, CURRENT_STAGE, SUBMITTED_BY_USERID
        ) VALUES (
            p_company_id, p_project_name, p_technology_type, p_scheme_type, p_sub_scheme_type,
            p_proposal_cost_cr, p_amount_sought_cr, v_is_online_fasc, 'ED_ROUTED', p_user_id
        ) RETURNING PROPOSAL_ID INTO p_out_proposal_id;

        -- Auto-assign to respective active ED if configured
        BEGIN
            SELECT OFFICER_ID INTO v_ed_officer_id
            FROM PIEP_PFC_OFFICERS
            WHERE UNIT_NAME = v_ed_unit AND DESIGNATION_ROLE = 'ED' AND IS_ACTIVE = 'Y'
            FETCH FIRST 1 ROW ONLY;

            INSERT INTO PIEP_OFFICER_ASSIGNMENTS (PROPOSAL_ID, OFFICER_ID, ASSIGNED_ROLE, IS_CURRENT_OWNER)
            VALUES (p_out_proposal_id, v_ed_officer_id, 'ED', 'Y');
        EXCEPTION
            WHEN NO_DATA_FOUND THEN NULL;
        END;

        -- Initialize Financial Summary row for One-Pager
        INSERT INTO PIEP_LOAN_FINANCIAL_SUMMARY (PROPOSAL_ID, PROJECT_COST_CR)
        VALUES (p_out_proposal_id, p_proposal_cost_cr);

        -- Audit Log
        INSERT INTO PIEP_AUDIT_LOGS (PROPOSAL_ID, ENTITY_NAME, ACTION_TYPE, NEW_VALUE, PERFORMED_BY_TYPE, PERFORMED_BY_ID, IP_ADDRESS)
        VALUES (p_out_proposal_id, 'LOAN_PROPOSAL', 'CREATED', 'ED_ROUTED', 'BORROWER', p_user_id, p_ip_address);

        COMMIT;
        p_out_status := 'SUCCESS';
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_out_status := 'ERROR: ' || SQLERRM;
    END SP_CREATE_LOAN_PROPOSAL;


    PROCEDURE SP_SUBMIT_UNIT_REVIEW(
        p_proposal_id       IN  NUMBER,
        p_unit_type         IN  VARCHAR2,
        p_officer_id        IN  NUMBER,
        p_review_status     IN  VARCHAR2,
        p_remarks           IN  VARCHAR2,
        p_ip_address        IN  VARCHAR2,
        p_out_proposal_no   OUT VARCHAR2,
        p_out_message       OUT VARCHAR2
    ) IS
        v_accepted_units NUMBER := 0;
        v_existing_no    VARCHAR2(30);
    BEGIN
        -- Upsert Unit Review
        MERGE INTO PIEP_PROPOSAL_UNIT_REVIEWS tgt
        USING (SELECT p_proposal_id AS pid, p_unit_type AS utype FROM DUAL) src
        ON (tgt.PROPOSAL_ID = src.pid AND tgt.UNIT_TYPE = src.utype)
        WHEN MATCHED THEN
            UPDATE SET REVIEWED_BY_OFFICER = p_officer_id,
                       REVIEW_STATUS = p_review_status,
                       REMARKS = p_remarks,
                       ACTION_DATE = CURRENT_TIMESTAMP
        WHEN NOT MATCHED THEN
            INSERT (PROPOSAL_ID, UNIT_TYPE, REVIEWED_BY_OFFICER, REVIEW_STATUS, REMARKS)
            VALUES (p_proposal_id, p_unit_type, p_officer_id, p_review_status, p_remarks);

        -- Handle Reject or Revise immediately
        IF p_review_status IN ('REJECTED', 'REVISE') THEN
            UPDATE PIEP_LOAN_PROPOSALS
            SET CURRENT_STAGE = CASE WHEN p_review_status = 'REJECTED' THEN 'REJECTED' ELSE 'REVISION_REQ' END,
                MODIFIED_ON = CURRENT_TIMESTAMP
            WHERE PROPOSAL_ID = p_proposal_id;
            p_out_message := 'Proposal marked as ' || p_review_status;
        ELSE
            -- Check if BOTH EA_UNIT and PROJECT_UNIT have ACCEPTED
            SELECT COUNT(*) INTO v_accepted_units
            FROM PIEP_PROPOSAL_UNIT_REVIEWS
            WHERE PROPOSAL_ID = p_proposal_id AND REVIEW_STATUS = 'ACCEPTED';

            SELECT PROPOSAL_NO INTO v_existing_no
            FROM PIEP_LOAN_PROPOSALS WHERE PROPOSAL_ID = p_proposal_id;

            IF v_accepted_units = 2 AND v_existing_no IS NULL THEN
                p_out_proposal_no := 'P/' || LPAD(SEQ_PIEP_PROPOSAL_NO.NEXTVAL, 6, '0');
                UPDATE PIEP_LOAN_PROPOSALS
                SET PROPOSAL_NO = p_out_proposal_no,
                    CURRENT_STAGE = 'REGISTERED',
                    MODIFIED_ON = CURRENT_TIMESTAMP
                WHERE PROPOSAL_ID = p_proposal_id;
                p_out_message := 'Dual-unit approval complete. Generated Proposal No: ' || p_out_proposal_no;
            ELSE
                p_out_proposal_no := v_existing_no;
                p_out_message := p_unit_type || ' accepted. Awaiting counterpart unit approval.';
            END IF;
        END IF;

        INSERT INTO PIEP_AUDIT_LOGS (PROPOSAL_ID, ENTITY_NAME, ACTION_TYPE, NEW_VALUE, PERFORMED_BY_TYPE, PERFORMED_BY_ID, IP_ADDRESS)
        VALUES (p_proposal_id, 'UNIT_REVIEW', p_unit_type || '_' || p_review_status, p_out_proposal_no, 'PFC_OFFICER', p_officer_id, p_ip_address);

        COMMIT;
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_out_message := 'ERROR: ' || SQLERRM;
    END SP_SUBMIT_UNIT_REVIEW;


    PROCEDURE SP_SAVE_CHAT_MESSAGE(
        p_proposal_id       IN  NUMBER,
        p_linked_thread_id  IN  NUMBER,
        p_channel_type      IN  VARCHAR2,
        p_sender_type       IN  VARCHAR2,
        p_sender_id         IN  NUMBER,
        p_sender_name       IN  VARCHAR2,
        p_message_text      IN  CLOB,
        p_attachment_doc_id IN  NUMBER,
        p_ip_address        IN  VARCHAR2,
        p_out_cursor        OUT SYS_REFCURSOR
    ) IS
        v_msg_id NUMBER;
    BEGIN
        INSERT INTO PIEP_CHAT_MESSAGES (
            PROPOSAL_ID, LINKED_THREAD_ID, CHANNEL_TYPE, SENDER_TYPE,
            SENDER_ID, SENDER_NAME, MESSAGE_TEXT, ATTACHMENT_DOC_ID, IP_ADDRESS
        ) VALUES (
            p_proposal_id, p_linked_thread_id, p_channel_type, p_sender_type,
            p_sender_id, p_sender_name, p_message_text, p_attachment_doc_id, p_ip_address
        ) RETURNING MESSAGE_ID INTO v_msg_id;

        COMMIT;

        OPEN p_out_cursor FOR
            SELECT m.*, d.ORIGINAL_FILE_NAME, d.FILE_SIZE_BYTES
            FROM PIEP_CHAT_MESSAGES m
            LEFT JOIN PIEP_PROJECT_DOCUMENTS d ON m.ATTACHMENT_DOC_ID = d.DOC_ID
            WHERE m.MESSAGE_ID = v_msg_id;
    END SP_SAVE_CHAT_MESSAGE;


    PROCEDURE SP_GET_CHAT_HISTORY(
        p_proposal_id       IN  NUMBER,
        p_channel_type      IN  VARCHAR2,
        p_out_cursor        OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN p_out_cursor FOR
            SELECT m.MESSAGE_ID, m.PROPOSAL_ID, m.LINKED_THREAD_ID, m.CHANNEL_TYPE,
                   m.SENDER_TYPE, m.SENDER_ID, m.SENDER_NAME, m.MESSAGE_TEXT,
                   m.ATTACHMENT_DOC_ID, d.ORIGINAL_FILE_NAME, m.SENT_ON,
                   (SELECT COUNT(*) FROM PIEP_CHAT_READ_RECEIPTS r WHERE r.MESSAGE_ID = m.MESSAGE_ID) AS READ_COUNT
            FROM PIEP_CHAT_MESSAGES m
            LEFT JOIN PIEP_PROJECT_DOCUMENTS d ON m.ATTACHMENT_DOC_ID = d.DOC_ID
            WHERE m.PROPOSAL_ID = p_proposal_id
              AND m.CHANNEL_TYPE = p_channel_type
            ORDER BY m.SENT_ON ASC;
    END SP_GET_CHAT_HISTORY;


    PROCEDURE SP_TRANSFER_OFFICER_RIGHTS(
        p_proposal_id       IN  NUMBER,
        p_old_officer_id    IN  NUMBER,
        p_new_officer_id    IN  NUMBER,
        p_assigned_role     IN  VARCHAR2,
        p_transferred_by    IN  NUMBER,
        p_remarks           IN  VARCHAR2,
        p_ip_address        IN  VARCHAR2,
        p_out_status        OUT VARCHAR2
    ) IS
    BEGIN
        UPDATE PIEP_OFFICER_ASSIGNMENTS
        SET IS_CURRENT_OWNER = 'N',
            TRANSFERRED_ON = CURRENT_TIMESTAMP,
            HANDOVER_REMARKS = p_remarks
        WHERE PROPOSAL_ID = p_proposal_id
          AND OFFICER_ID = p_old_officer_id
          AND ASSIGNED_ROLE = p_assigned_role
          AND IS_CURRENT_OWNER = 'Y';

        INSERT INTO PIEP_OFFICER_ASSIGNMENTS (
            PROPOSAL_ID, OFFICER_ID, ASSIGNED_ROLE, IS_CURRENT_OWNER, ASSIGNED_BY, HANDOVER_REMARKS
        ) VALUES (
            p_proposal_id, p_new_officer_id, p_assigned_role, 'Y', p_transferred_by, p_remarks
        );

        INSERT INTO PIEP_AUDIT_LOGS (PROPOSAL_ID, ENTITY_NAME, ACTION_TYPE, OLD_VALUE, NEW_VALUE, PERFORMED_BY_TYPE, PERFORMED_BY_ID, IP_ADDRESS)
        VALUES (p_proposal_id, 'OFFICER_HANDOVER', p_assigned_role, TO_CHAR(p_old_officer_id), TO_CHAR(p_new_officer_id), 'PFC_OFFICER', p_transferred_by, p_ip_address);

        COMMIT;
        p_out_status := 'SUCCESS';
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            p_out_status := 'ERROR: ' || SQLERRM;
    END SP_TRANSFER_OFFICER_RIGHTS;


    PROCEDURE SP_GET_PROJECT_ONE_PAGER(
        p_search_term       IN  VARCHAR2,
        p_out_summary       OUT SYS_REFCURSOR,
        p_out_officers      OUT SYS_REFCURSOR,
        p_out_documents     OUT SYS_REFCURSOR
    ) IS
        v_proposal_id NUMBER;
    BEGIN
        SELECT p.PROPOSAL_ID INTO v_proposal_id
        FROM PIEP_LOAN_PROPOSALS p
        JOIN PIEP_BORROWER_COMPANIES c ON p.COMPANY_ID = c.COMPANY_ID
        WHERE UPPER(p.PROPOSAL_NO) = UPPER(p_search_term)
           OR UPPER(p.LOAN_NO) = UPPER(p_search_term)
           OR UPPER(c.COMPANY_NAME) LIKE '%' || UPPER(p_search_term) || '%'
        FETCH FIRST 1 ROW ONLY;

        OPEN p_out_summary FOR
            SELECT p.PROPOSAL_ID, p.PROPOSAL_NO, p.LOAN_NO, p.PROJECT_NAME, p.TECHNOLOGY_TYPE,
                   p.SCHEME_TYPE, p.CURRENT_STAGE, c.COMPANY_NAME, c.SECTOR, c.STATE_NAME,
                   f.PROJECT_COST_CR, f.DEBT_EQUITY_RATIO, f.SANCTIONED_LOAN_CR,
                   f.DISBURSED_AMT_CR, f.OUTSTANDING_AMT_CR, f.COD_DATE,
                   f.REPAYMENT_STATUS, f.SECURITY_STATUS
            FROM PIEP_LOAN_PROPOSALS p
            JOIN PIEP_BORROWER_COMPANIES c ON p.COMPANY_ID = c.COMPANY_ID
            LEFT JOIN PIEP_LOAN_FINANCIAL_SUMMARY f ON p.PROPOSAL_ID = f.PROPOSAL_ID
            WHERE p.PROPOSAL_ID = v_proposal_id;

        OPEN p_out_officers FOR
            SELECT a.ASSIGNED_ROLE, o.EMP_CODE, o.FULL_NAME, o.UNIT_NAME, o.EMAIL_ID, a.ASSIGNED_ON
            FROM PIEP_OFFICER_ASSIGNMENTS a
            JOIN PIEP_PFC_OFFICERS o ON a.OFFICER_ID = o.OFFICER_ID
            WHERE a.PROPOSAL_ID = v_proposal_id AND a.IS_CURRENT_OWNER = 'Y';

        OPEN p_out_documents FOR
            SELECT DOC_ID, DOC_CATEGORY, PERIOD_OR_REF, ORIGINAL_FILE_NAME, UPLOADED_BY_ROLE, UPLOADED_ON
            FROM PIEP_PROJECT_DOCUMENTS
            WHERE PROPOSAL_ID = v_proposal_id AND IS_DELETED = 'N'
            ORDER BY UPLOADED_ON DESC;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            OPEN p_out_summary FOR SELECT NULL AS PROPOSAL_ID FROM DUAL WHERE 1 = 0;
            OPEN p_out_officers FOR SELECT NULL AS ASSIGNED_ROLE FROM DUAL WHERE 1 = 0;
            OPEN p_out_documents FOR SELECT NULL AS DOC_ID FROM DUAL WHERE 1 = 0;
    END SP_GET_PROJECT_ONE_PAGER;

END PKG_PIEP_CORE;
/