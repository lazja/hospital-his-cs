-- ============================================================================
-- 「澄心 HIS」v2.1 — P1 门诊闭环与合理用药建表脚本 (PostgreSQL)
-- 涵盖 Schema: patient, outpatient, rx_review, pharmacy, billing
-- ============================================================================

-- ============================================================================
-- 域 3：患者主索引与结构化过敏史 (patient)
-- ============================================================================
CREATE TABLE IF NOT EXISTS patient.patient (
    id                  BIGINT PRIMARY KEY,
    patient_no          VARCHAR(32)  NOT NULL UNIQUE,
    name                VARCHAR(64)  NOT NULL,
    pinyin_code         VARCHAR(64),
    gender              SMALLINT     NOT NULL DEFAULT 1, -- 1:男 2:女 9:未知
    birth_date          DATE         NOT NULL DEFAULT '1980-01-01',
    id_card_mask        VARCHAR(32),
    phone_mask          VARCHAR(32),
    fee_type            SMALLINT     NOT NULL DEFAULT 1, -- 1:自费 2:职工医保 3:居民医保
    allergy_summary     VARCHAR(256),                    -- 过敏史摘要（列表/Banner 快速展示）
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_deleted          SMALLINT     NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_patient_name ON patient.patient(name);

CREATE TABLE IF NOT EXISTS patient.patient_allergy (
    id                  BIGINT PRIMARY KEY,
    patient_id          BIGINT       NOT NULL,
    allergen_type       SMALLINT     NOT NULL DEFAULT 1, -- 1:药物 2:食物 3:对比剂/其他
    allergen_code       VARCHAR(32)  NOT NULL,           -- 过敏组编码（如 PENICILLIN / SULFA）
    allergen_name       VARCHAR(64)  NOT NULL,
    severity            SMALLINT     NOT NULL DEFAULT 2, -- 1:轻 2:中 3:重/休克
    reaction_desc       VARCHAR(256),
    is_active           SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS idx_patient_allergy_pid ON patient.patient_allergy(patient_id);

-- ============================================================================
-- 域 4：门诊排班、挂号、诊断与处方 (outpatient)
-- ============================================================================
CREATE TABLE IF NOT EXISTS outpatient.schedule (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT       NOT NULL,
    schedule_date       DATE         NOT NULL,
    time_slot           SMALLINT     NOT NULL DEFAULT 1, -- 1:上午 2:下午 3:急诊
    dept_id             BIGINT       NOT NULL,
    doctor_id           BIGINT       NOT NULL,
    reg_type            SMALLINT     NOT NULL DEFAULT 1, -- 1:普通 2:专家 3:急诊
    charge_item_id      BIGINT       NOT NULL,
    total_quota         INT          NOT NULL DEFAULT 40,
    used_quota          INT          NOT NULL DEFAULT 0,
    status              SMALLINT     NOT NULL DEFAULT 1,
    row_version         INT          NOT NULL DEFAULT 1
);
CREATE INDEX IF NOT EXISTS idx_op_schedule_date ON outpatient.schedule(schedule_date, campus_id);

CREATE TABLE IF NOT EXISTS outpatient.visit (
    id                  BIGINT PRIMARY KEY,
    visit_no            VARCHAR(32)  NOT NULL UNIQUE,
    campus_id           BIGINT       NOT NULL,
    patient_id          BIGINT       NOT NULL,
    schedule_id         BIGINT       NOT NULL,
    dept_id             BIGINT       NOT NULL,
    doctor_id           BIGINT       NOT NULL,
    queue_no            INT          NOT NULL,
    fee_type            SMALLINT     NOT NULL DEFAULT 1,
    visit_status        SMALLINT     NOT NULL DEFAULT 0, -- 0:待诊 1:接诊中 2:已诊毕 3:已退号
    reg_time            TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    chief_complaint     VARCHAR(512),
    main_diag_name      VARCHAR(128)
);
CREATE INDEX IF NOT EXISTS idx_op_visit_dept ON outpatient.visit(dept_id, reg_time DESC);

CREATE TABLE IF NOT EXISTS outpatient.diagnosis (
    id                  BIGINT PRIMARY KEY,
    visit_id            BIGINT       NOT NULL,
    icd_code            VARCHAR(32)  NOT NULL,
    diag_name           VARCHAR(128) NOT NULL,
    is_main             SMALLINT     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS outpatient.prescription (
    id                  BIGINT PRIMARY KEY,
    presc_no            VARCHAR(32)    NOT NULL UNIQUE,
    campus_id           BIGINT         NOT NULL,
    visit_id            BIGINT         NOT NULL,
    patient_id          BIGINT         NOT NULL,
    dept_id             BIGINT         NOT NULL,
    doctor_id           BIGINT         NOT NULL,
    rx_review_status    SMALLINT       NOT NULL DEFAULT 1, -- 1:通过 2:警示医生确认 3:拦截
    status              SMALLINT       NOT NULL DEFAULT 1, -- 1:待收费 2:已收费待发药 3:已发药 4:已退药待退费 5:已退费 9:作废
    total_amount        NUMERIC(18, 2) NOT NULL DEFAULT 0,
    signature_id        BIGINT,
    created_at          TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS idx_op_presc_status ON outpatient.prescription(status, created_at DESC);

CREATE TABLE IF NOT EXISTS outpatient.prescription_detail (
    id                  BIGINT PRIMARY KEY,
    presc_id            BIGINT         NOT NULL,
    charge_item_id      BIGINT         NOT NULL,
    drug_id             BIGINT,
    item_name           VARCHAR(128)   NOT NULL,
    spec                VARCHAR(64),
    dosage              VARCHAR(32),
    usage_freq          VARCHAR(64),
    quantity            NUMERIC(12, 4) NOT NULL,
    unit                VARCHAR(16)    NOT NULL,
    unit_price          NUMERIC(18, 4) NOT NULL,
    amount              NUMERIC(18, 2) NOT NULL,
    exec_dept_id        BIGINT
);
CREATE INDEX IF NOT EXISTS idx_op_presc_dtl_pid ON outpatient.prescription_detail(presc_id);

-- ============================================================================
-- 域 11：自研合理用药系统 (rx_review)
-- ============================================================================
CREATE TABLE IF NOT EXISTS rx_review.drug_knowledge (
    id                  BIGINT PRIMARY KEY,
    drug_id             BIGINT       NOT NULL UNIQUE,
    atc_code            VARCHAR(16)  NOT NULL,
    ingredient_name     VARCHAR(128) NOT NULL,
    allergy_group_code  VARCHAR(32),          -- 如 PENICILLIN / SULFA
    max_single_qty      NUMERIC(12,4),
    source_ref          VARCHAR(256) NOT NULL,
    review_status       SMALLINT     NOT NULL DEFAULT 2, -- 0:草稿 1:待复核 2:已药师复核发布
    reviewed_by         BIGINT,
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS rx_review.review_log (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT       NOT NULL,
    patient_id          BIGINT       NOT NULL,
    visit_id            BIGINT       NOT NULL,
    doctor_id           BIGINT       NOT NULL,
    max_level           SMALLINT     NOT NULL, -- 0:通过 1:提示 2:警示 3:禁止拦截
    summary_msg         VARCHAR(512) NOT NULL,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 域 13：药房与批次库存 (pharmacy)
-- ============================================================================
CREATE TABLE IF NOT EXISTS pharmacy.drug (
    id                  BIGINT PRIMARY KEY,
    charge_item_id      BIGINT       NOT NULL UNIQUE,
    drug_code           VARCHAR(32)  NOT NULL UNIQUE,
    generic_name        VARCHAR(128) NOT NULL,
    spec                VARCHAR(64)  NOT NULL,
    unit                VARCHAR(16)  NOT NULL,
    control_level       SMALLINT     NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS pharmacy.stock_batch (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT         NOT NULL,
    warehouse_id        BIGINT         NOT NULL,
    drug_id             BIGINT         NOT NULL,
    batch_no            VARCHAR(64)    NOT NULL,
    expire_date         DATE           NOT NULL,
    retail_price        NUMERIC(18, 4) NOT NULL,
    qty_available       NUMERIC(12, 4) NOT NULL DEFAULT 0,
    qty_frozen          NUMERIC(12, 4) NOT NULL DEFAULT 0,
    row_version         INT            NOT NULL DEFAULT 1,
    UNIQUE (warehouse_id, drug_id, batch_no, expire_date)
);
CREATE INDEX IF NOT EXISTS idx_pha_batch_fefo ON pharmacy.stock_batch(warehouse_id, drug_id, expire_date ASC);

CREATE TABLE IF NOT EXISTS pharmacy.stock_ledger (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT         NOT NULL,
    warehouse_id        BIGINT         NOT NULL,
    drug_id             BIGINT         NOT NULL,
    batch_id            BIGINT         NOT NULL,
    biz_type            SMALLINT       NOT NULL, -- 1:入库 6:门诊发药 7:门诊退药
    biz_order_id        BIGINT         NOT NULL,
    change_qty          NUMERIC(12, 4) NOT NULL,
    after_qty           NUMERIC(12, 4) NOT NULL,
    operator_id         BIGINT         NOT NULL,
    created_at          TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 域 15：财务收费、红冲与日结 (billing)
-- ============================================================================
CREATE TABLE IF NOT EXISTS billing.charge_detail (
    id                  BIGINT PRIMARY KEY,
    campus_id           BIGINT         NOT NULL,
    patient_id          BIGINT         NOT NULL,
    visit_type          SMALLINT       NOT NULL DEFAULT 1,
    visit_id            BIGINT         NOT NULL,
    source_type         SMALLINT       NOT NULL, -- 1:挂号 2:门诊处方
    source_id           BIGINT         NOT NULL,
    charge_item_id      BIGINT         NOT NULL,
    item_name           VARCHAR(128)   NOT NULL,
    fee_class_code      VARCHAR(16)    NOT NULL,
    unit_price          NUMERIC(18, 4) NOT NULL,
    quantity            NUMERIC(12, 4) NOT NULL,
    total_amount        NUMERIC(18, 2) NOT NULL,
    order_dept_id       BIGINT         NOT NULL,
    exec_dept_id        BIGINT         NOT NULL,
    refund_origin_id    BIGINT,
    settlement_id       BIGINT,
    charge_time         TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    operator_id         BIGINT         NOT NULL
);

CREATE TABLE IF NOT EXISTS billing.settlement (
    id                  BIGINT PRIMARY KEY,
    settle_no           VARCHAR(32)    NOT NULL UNIQUE,
    campus_id           BIGINT         NOT NULL,
    patient_id          BIGINT         NOT NULL,
    patient_name        VARCHAR(64)    NOT NULL,
    visit_type          SMALLINT       NOT NULL DEFAULT 1,
    visit_id            BIGINT         NOT NULL,
    presc_id            BIGINT,
    total_amount        NUMERIC(18, 2) NOT NULL,
    self_pay_amount     NUMERIC(18, 2) NOT NULL,
    pay_channel         SMALLINT       NOT NULL DEFAULT 2, -- 1:现金 2:聚合扫码 3:银行卡
    is_refund           SMALLINT       NOT NULL DEFAULT 0,
    refund_origin_id    BIGINT,
    daily_close_id      BIGINT,
    cashier_id          BIGINT         NOT NULL,
    settle_time         TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS billing.daily_close (
    id                  BIGINT PRIMARY KEY,
    close_no            VARCHAR(32)    NOT NULL UNIQUE,
    campus_id           BIGINT         NOT NULL,
    cashier_id          BIGINT         NOT NULL,
    total_income        NUMERIC(18, 2) NOT NULL,
    total_refund        NUMERIC(18, 2) NOT NULL,
    net_amount          NUMERIC(18, 2) NOT NULL,
    settle_count        INT            NOT NULL,
    created_at          TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP
);
