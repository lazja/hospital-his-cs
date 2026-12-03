-- ============================================================================
-- 「澄心 HIS」v2.1 — P0 核心底座建表脚本 (PostgreSQL 18 / 兼容达梦 DM8 & 金仓 KES)
-- 说明：一院多区（同一法人单账套）、18 个模块 Schema、闭环节点、自建 PKI、等保三级哈希链审计
-- ============================================================================

-- 1. 创建全院 18 个业务模块 Schema
CREATE SCHEMA IF NOT EXISTS identity;
CREATE SCHEMA IF NOT EXISTS masterdata;
CREATE SCHEMA IF NOT EXISTS patient;
CREATE SCHEMA IF NOT EXISTS outpatient;
CREATE SCHEMA IF NOT EXISTS inpatient;
CREATE SCHEMA IF NOT EXISTS orders;
CREATE SCHEMA IF NOT EXISTS nursing;
CREATE SCHEMA IF NOT EXISTS emr;
CREATE SCHEMA IF NOT EXISTS lis;
CREATE SCHEMA IF NOT EXISTS ris;
CREATE SCHEMA IF NOT EXISTS rx_review;
CREATE SCHEMA IF NOT EXISTS pki;
CREATE SCHEMA IF NOT EXISTS pharmacy;
CREATE SCHEMA IF NOT EXISTS materials;
CREATE SCHEMA IF NOT EXISTS billing;
CREATE SCHEMA IF NOT EXISTS integration;
CREATE SCHEMA IF NOT EXISTS analytics;
CREATE SCHEMA IF NOT EXISTS audit;

-- ============================================================================
-- 域 1：组织、院区、人员与权限 (identity)
-- ============================================================================

CREATE TABLE IF NOT EXISTS identity.hospital (
    id                  BIGINT PRIMARY KEY,
    hospital_code       VARCHAR(32)  NOT NULL UNIQUE,
    hospital_name       VARCHAR(128) NOT NULL,
    org_credit_code     VARCHAR(32),
    medicare_org_code   VARCHAR(64),
    grade               VARCHAR(32)  DEFAULT '三级甲等',
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS identity.campus (
    id                  BIGINT PRIMARY KEY,
    hospital_id         BIGINT       NOT NULL,
    campus_code         VARCHAR(32)  NOT NULL UNIQUE,
    campus_name         VARCHAR(64)  NOT NULL,
    address             VARCHAR(256),
    is_main             SMALLINT     NOT NULL DEFAULT 0,
    is_enabled          SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS identity.department (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT       NOT NULL,
    parent_id           BIGINT       NOT NULL DEFAULT 0,
    dept_code           VARCHAR(32)  NOT NULL UNIQUE,
    dept_name           VARCHAR(64)  NOT NULL,
    std_dept_code       VARCHAR(32),
    dept_type           SMALLINT     NOT NULL, -- 1:门诊 2:住院临床 3:病区 4:检验 5:影像 6:其他医技 7:门诊药房 8:住院药房 9:药库 10:物资 11:收费 12:行政
    pinyin_code         VARCHAR(32),
    is_enabled          SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_identity_dept_campus ON identity.department(campus_id);

CREATE TABLE IF NOT EXISTS identity.ward_bed (
    id                      BIGINT PRIMARY KEY,
    campus_id               BIGINT      NOT NULL,
    ward_id                 BIGINT      NOT NULL,
    room_no                 VARCHAR(16),
    bed_no                  VARCHAR(16) NOT NULL,
    bed_type                SMALLINT    NOT NULL DEFAULT 1, -- 1:普通 2:加床 3:监护 4:日间
    bed_charge_item_id      BIGINT,
    bed_status              SMALLINT    NOT NULL DEFAULT 0, -- 0:空床 1:在用 2:预约 3:维修
    current_admission_id    BIGINT,
    row_version             INT         NOT NULL DEFAULT 1,
    created_at              TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at              TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted              SMALLINT    NOT NULL DEFAULT 0,
    UNIQUE (ward_id, bed_no)
);

CREATE TABLE IF NOT EXISTS identity.staff (
    id                  BIGINT PRIMARY KEY,
    emp_no              VARCHAR(32)  NOT NULL UNIQUE,
    username            VARCHAR(64)  NOT NULL UNIQUE,
    password_hash       VARCHAR(256) NOT NULL,
    password_updated_at TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    login_fail_count    SMALLINT     NOT NULL DEFAULT 0,
    locked_until        TIMESTAMPTZ,
    real_name           VARCHAR(64)  NOT NULL,
    id_card_enc         VARCHAR(256),
    id_card_hash        CHAR(64),
    practice_cert_no    VARCHAR(64),
    title_level         SMALLINT     NOT NULL DEFAULT 1, -- 1:住院医 2:主治 3:副高 4:正高 5:护士 6:药师 7:技师 9:管理
    prescribe_right     SMALLINT     NOT NULL DEFAULT 0,
    antibiotic_level    SMALLINT     NOT NULL DEFAULT 0,
    narcotic_right      SMALLINT     NOT NULL DEFAULT 0,
    surgery_level       SMALLINT     NOT NULL DEFAULT 0,
    sign_image_key      VARCHAR(256),
    is_enabled          SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS identity.role (
    id                  BIGINT PRIMARY KEY,
    role_code           VARCHAR(32)  NOT NULL UNIQUE,
    role_name           VARCHAR(64)  NOT NULL,
    role_category       SMALLINT     NOT NULL DEFAULT 1, -- 1:业务 2:系统管理员 3:安全管理员 4:审计管理员
    is_enabled          SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS identity.permission (
    id                  BIGINT PRIMARY KEY,
    perm_code           VARCHAR(64)  NOT NULL UNIQUE,
    perm_name           VARCHAR(64)  NOT NULL,
    module_name         VARCHAR(32)  NOT NULL,
    sort_no             INT          NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS identity.role_permission (
    id                  BIGINT PRIMARY KEY,
    role_id             BIGINT       NOT NULL,
    perm_code           VARCHAR(64)  NOT NULL,
    UNIQUE (role_id, perm_code)
);

CREATE TABLE IF NOT EXISTS identity.staff_scope (
    id                  BIGINT PRIMARY KEY,
    staff_id            BIGINT       NOT NULL,
    campus_id           BIGINT       NOT NULL,
    dept_id             BIGINT       NOT NULL,
    role_id             BIGINT       NOT NULL,
    is_default          SMALLINT     NOT NULL DEFAULT 0,
    UNIQUE (staff_id, dept_id, role_id)
);
CREATE INDEX IF NOT EXISTS idx_staff_scope_staff ON identity.staff_scope(staff_id);

CREATE TABLE IF NOT EXISTS identity.staff_permission_override (
    id                  BIGINT PRIMARY KEY,
    staff_id            BIGINT       NOT NULL,
    perm_code           VARCHAR(64)  NOT NULL,
    effect              SMALLINT     NOT NULL, -- 1:加权 -1:减权
    UNIQUE (staff_id, perm_code)
);

-- ============================================================================
-- 域 2：主数据与字典中心 (masterdata)
-- ============================================================================

CREATE TABLE IF NOT EXISTS masterdata.charge_item (
    id                      BIGINT PRIMARY KEY,
    item_code               VARCHAR(32)    NOT NULL UNIQUE,
    item_name               VARCHAR(128)   NOT NULL,
    item_category           SMALLINT       NOT NULL, -- 1:西药 2:中成药 3:草药 4:检查 5:检验 6:治疗 7:手术 8:耗材 9:床位护理 10:挂号诊查
    fee_class_code          VARCHAR(16)    NOT NULL,
    medicare_std_code       VARCHAR(64),             -- 国家医保贯标编码预留
    medicare_fee_grade      SMALLINT,
    spec                    VARCHAR(64),
    unit                    VARCHAR(16)    NOT NULL,
    unit_price              NUMERIC(18, 4) NOT NULL,
    default_exec_dept_id    BIGINT,
    pinyin_code             VARCHAR(64),
    wubi_code               VARCHAR(64),
    dict_version            BIGINT         NOT NULL DEFAULT 1,
    is_enabled              SMALLINT       NOT NULL DEFAULT 1,
    created_at              TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at              TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted              SMALLINT       NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_charge_item_pinyin ON masterdata.charge_item(pinyin_code);
CREATE INDEX IF NOT EXISTS idx_charge_item_ver ON masterdata.charge_item(dict_version);

CREATE TABLE IF NOT EXISTS masterdata.icd_diagnosis (
    id                  BIGINT PRIMARY KEY,
    icd_code            VARCHAR(32)  NOT NULL UNIQUE,
    diag_name           VARCHAR(128) NOT NULL,
    medicare_diag_code  VARCHAR(32),
    diag_type           SMALLINT     NOT NULL DEFAULT 1,
    pinyin_code         VARCHAR(64),
    wubi_code           VARCHAR(64),
    dict_version        BIGINT       NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS masterdata.dict_item (
    id                  BIGINT PRIMARY KEY,
    dict_type           VARCHAR(32)  NOT NULL,
    item_code           VARCHAR(32)  NOT NULL,
    item_name           VARCHAR(64)  NOT NULL,
    ext_json            JSONB,
    sort_no             INT          NOT NULL DEFAULT 0,
    dict_version        BIGINT       NOT NULL DEFAULT 1,
    UNIQUE (dict_type, item_code)
);

CREATE TABLE IF NOT EXISTS masterdata.sys_param (
    id                  BIGINT PRIMARY KEY,
    param_key           VARCHAR(64)  NOT NULL,
    scope_type          SMALLINT     NOT NULL DEFAULT 1, -- 1:全院 2:院区 3:科室
    scope_id            BIGINT       NOT NULL DEFAULT 0,
    param_value         VARCHAR(512) NOT NULL,
    remark              VARCHAR(256),
    UNIQUE (param_key, scope_type, scope_id)
);

CREATE TABLE IF NOT EXISTS masterdata.dict_version (
    dict_name           VARCHAR(64) PRIMARY KEY,
    current_version     BIGINT      NOT NULL DEFAULT 1,
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 域 6：统一闭环与危急值 (orders)
-- ============================================================================

CREATE TABLE IF NOT EXISTS orders.closed_loop_instance (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT      NOT NULL,
    loop_type           VARCHAR(32) NOT NULL, -- MED_ORAL / MED_IV / LAB / EXAM / UDI_MAT / CRITICAL
    patient_id          BIGINT      NOT NULL,
    visit_type          SMALLINT    NOT NULL,
    visit_id            BIGINT      NOT NULL,
    source_order_id     BIGINT,
    current_node        VARCHAR(32) NOT NULL,
    is_completed        SMALLINT    NOT NULL DEFAULT 0,
    started_at          TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    completed_at        TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS orders.closed_loop_event (
    id                  BIGINT PRIMARY KEY,
    instance_id         BIGINT      NOT NULL,
    node_code           VARCHAR(32) NOT NULL,
    operator_id         BIGINT      NOT NULL,
    dept_id             BIGINT,
    terminal_id         VARCHAR(64),
    scan_token          VARCHAR(128),
    occurred_at         TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ext_json            JSONB
);
CREATE INDEX IF NOT EXISTS idx_cl_event_inst ON orders.closed_loop_event(instance_id);

CREATE TABLE IF NOT EXISTS orders.critical_value_alert (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT       NOT NULL,
    source_type         SMALLINT     NOT NULL, -- 1:LIS 2:PACS 3:其他医技
    source_report_id    BIGINT,
    patient_id          BIGINT       NOT NULL,
    patient_name        VARCHAR(64)  NOT NULL,
    visit_type          SMALLINT     NOT NULL,
    visit_id            BIGINT       NOT NULL,
    dept_id             BIGINT       NOT NULL,
    ward_name           VARCHAR(64),
    bed_no              VARCHAR(16),
    item_name           VARCHAR(128) NOT NULL,
    result_value        VARCHAR(128) NOT NULL,
    alert_desc          VARCHAR(256) NOT NULL,
    reporter_id         BIGINT       NOT NULL,
    reported_at         TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    doctor_handle_by    BIGINT,
    doctor_handle_at    TIMESTAMPTZ,
    handle_note         VARCHAR(512),
    escalate_level      SMALLINT     NOT NULL DEFAULT 0,
    status              SMALLINT     NOT NULL DEFAULT 0 -- 0:待处置 1:护士已收 2:已处置闭环
);
CREATE INDEX IF NOT EXISTS idx_crit_status ON orders.critical_value_alert(status, reported_at DESC);

-- ============================================================================
-- 域 12：自建 PKI 与电子签名 (pki)
-- ============================================================================

CREATE TABLE IF NOT EXISTS pki.ca_authority (
    id                  BIGINT PRIMARY KEY,
    ca_name             VARCHAR(128) NOT NULL,
    ca_type             SMALLINT     NOT NULL, -- 1:离线根CA 2:在线签发CA
    subject_dn          VARCHAR(256) NOT NULL,
    cert_pem            TEXT         NOT NULL,
    valid_from          TIMESTAMPTZ  NOT NULL,
    valid_to            TIMESTAMPTZ  NOT NULL,
    status              SMALLINT     NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS pki.certificate (
    id                  BIGINT PRIMARY KEY,
    staff_id            BIGINT       NOT NULL,
    serial_no           VARCHAR(64)  NOT NULL UNIQUE,
    subject_dn          VARCHAR(256) NOT NULL,
    public_key_pem      TEXT         NOT NULL,
    private_key_enc     TEXT,
    key_medium          SMALLINT     NOT NULL DEFAULT 2, -- 1:SKF UKey 2:服务端托管
    valid_from          TIMESTAMPTZ  NOT NULL,
    valid_to            TIMESTAMPTZ  NOT NULL,
    cert_status         SMALLINT     NOT NULL DEFAULT 1, -- 1:有效 2:挂起 3:吊销 4:过期
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS idx_pki_cert_staff ON pki.certificate(staff_id);

CREATE TABLE IF NOT EXISTS pki.signature (
    id                  BIGINT PRIMARY KEY,
    provider_type       SMALLINT     NOT NULL DEFAULT 1, -- 1:自建SM2-PKI 2:持牌CA
    biz_type            VARCHAR(32)  NOT NULL,
    biz_id              BIGINT       NOT NULL,
    signer_id           BIGINT       NOT NULL,
    cert_serial_no      VARCHAR(64)  NOT NULL,
    plain_sm3_hash      CHAR(64)     NOT NULL,
    signature_b64       TEXT         NOT NULL,
    tsa_token_b64       TEXT,
    signed_at           TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS idx_pki_sig_biz ON pki.signature(biz_type, biz_id);

-- ============================================================================
-- 域 16：幂等防重 (integration)
-- ============================================================================

CREATE TABLE IF NOT EXISTS integration.idempotency_record (
    idempotency_key     VARCHAR(128) PRIMARY KEY,
    request_hash        CHAR(64)     NOT NULL,
    response_status     INT          NOT NULL,
    response_body       TEXT,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expires_at          TIMESTAMPTZ  NOT NULL
);

-- ============================================================================
-- 域 18：等保三级不可篡改审计日志 (audit)
-- ============================================================================

CREATE TABLE IF NOT EXISTS audit.security_audit_log (
    id                  BIGINT PRIMARY KEY,
    trace_id            VARCHAR(64)  NOT NULL,
    campus_id           BIGINT,
    staff_id            BIGINT       NOT NULL,
    dept_id             BIGINT,
    terminal_id         VARCHAR(64),
    client_ip           VARCHAR(45),
    action_type         VARCHAR(64)  NOT NULL,
    target_schema       VARCHAR(64),
    target_table        VARCHAR(64),
    target_id           BIGINT,
    before_json         JSONB,
    after_json          JSONB,
    prev_hash           CHAR(64)     NOT NULL,
    record_hash         CHAR(64)     NOT NULL,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS idx_audit_time ON audit.security_audit_log(created_at DESC);
CREATE INDEX IF NOT EXISTS idx_audit_staff ON audit.security_audit_log(staff_id);
