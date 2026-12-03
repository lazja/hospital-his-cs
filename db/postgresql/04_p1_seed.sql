-- ============================================================================
-- 「澄心 HIS」v2.1 — P1 门诊闭环与合理用药种子数据
-- ============================================================================

-- 1. 演示患者与结构化过敏史（王建国对青霉素重度过敏，用于实时演示合理用药拦截）
INSERT INTO patient.patient (id, patient_no, name, pinyin_code, gender, birth_date, id_card_mask, phone_mask, fee_type, allergy_summary) VALUES
(900001, 'P20260001', '王建国', 'WJG', 1, '1972-05-14', '3201**********1234', '138****8801', 2, '青霉素过敏（重度）'),
(900002, 'P20260002', '林小梅', 'LXM', 2, '1984-09-21', '3201**********5678', '139****6612', 3, NULL),
(900003, 'P20260003', '赵德明', 'ZDM', 1, '1959-11-03', '3201**********9012', '137****3399', 2, '磺胺类药物过敏')
ON CONFLICT (id) DO NOTHING;

INSERT INTO patient.patient_allergy (id, patient_id, allergen_type, allergen_code, allergen_name, severity, reaction_desc) VALUES
(910001, 900001, 1, 'PENICILLIN', '青霉素类抗菌药物', 3, '既往注射青霉素后出现全身皮疹、喉头水肿，严格禁用'),
(910002, 900003, 1, 'SULFA',      '磺胺类药物',       2, '口服后全身荨麻疹')
ON CONFLICT (id) DO NOTHING;

-- 2. 药品目录（关联 masterdata.charge_item 5003~5006）
INSERT INTO pharmacy.drug (id, charge_item_id, drug_code, generic_name, spec, unit, control_level) VALUES
(7001, 5003, 'DRG001', '阿司匹林肠溶片',            '100mg×30片/盒', '盒', 0),
(7002, 5004, 'DRG002', '阿托伐他汀钙片（立普妥）',  '20mg×7片/盒',   '盒', 0),
(7003, 5005, 'DRG003', '琥珀酸美托洛尔缓释片',      '47.5mg×7片/盒', '盒', 0),
(7004, 5006, 'DRG004', '阿莫西林胶囊',              '0.5g×24粒/盒',  '盒', 0)
ON CONFLICT (id) DO NOTHING;

-- 3. 合理用药药品知识库（已药师复核发布，含权威来源）
INSERT INTO rx_review.drug_knowledge (id, drug_id, atc_code, ingredient_name, allergy_group_code, max_single_qty, source_ref, review_status, reviewed_by) VALUES
(7101, 7001, 'B01AC06', '阿司匹林',       NULL,         5,  '《阿司匹林肠溶片说明书 2025版》', 2, 4005),
(7102, 7002, 'C10AA05', '阿托伐他汀钙',   NULL,         8,  '《阿托伐他汀钙片说明书 2025版》', 2, 4005),
(7103, 7003, 'C07AB02', '美托洛尔',       NULL,         6,  '《琥珀酸美托洛尔缓释片说明书 2025版》', 2, 4005),
(7104, 7004, 'J01CA04', '阿莫西林',       'PENICILLIN', 3,  '《阿莫西林胶囊说明书 2025版》',   2, 4005)
ON CONFLICT (id) DO NOTHING;

-- 4. 药房多批次效期库存（主院区门诊药房 1004 + 东院门诊药房 2003，含近效期批次供 FEFO 验证）
INSERT INTO pharmacy.stock_batch (id, campus_id, warehouse_id, drug_id, batch_no, expire_date, retail_price, qty_available, qty_frozen) VALUES
(7201, 101, 1004, 7001, 'B202601A', '2027-02-28', 15.6000, 120, 0),
(7202, 101, 1004, 7001, 'B202606B', '2028-06-30', 15.6000, 300, 0),
(7203, 101, 1004, 7002, 'B202602A', '2027-03-31', 29.6000, 80,  0),
(7204, 101, 1004, 7002, 'B202608B', '2028-08-31', 29.6000, 200, 0),
(7205, 101, 1004, 7003, 'B202603A', '2027-05-31', 21.4000, 150, 0),
(7206, 101, 1004, 7004, 'B202604A', '2027-04-30', 18.5000, 200, 0),
(7207, 102, 2003, 7001, 'E202601A', '2027-04-30', 15.6000, 100, 0),
(7208, 102, 2003, 7002, 'E202602A', '2027-06-30', 29.6000, 100, 0)
ON CONFLICT (id) DO NOTHING;

-- 5. 今日排班号源（动态按 CURRENT_DATE，确保每天启动均可直接挂号）
INSERT INTO outpatient.schedule (id, campus_id, schedule_date, time_slot, dept_id, doctor_id, reg_type, charge_item_id, total_quota, used_quota) VALUES
(8001, 101, CURRENT_DATE, 1, 1002, 4002, 2, 5002, 30, 0),
(8002, 101, CURRENT_DATE, 2, 1002, 4002, 1, 5001, 40, 0),
(8003, 102, CURRENT_DATE, 1, 2001, 4002, 2, 5002, 30, 0)
ON CONFLICT (id) DO NOTHING;
