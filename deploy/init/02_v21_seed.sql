-- ============================================================================
-- 「澄心 HIS」v2.1 — P0 种子数据（一院多区演示数据）
-- 初始密码均为 Admin@123 (SHA256("HIS_SALT_2026:Admin@123"))
-- ============================================================================

-- 1. 医院与三院区
INSERT INTO identity.hospital (id, hospital_code, hospital_name, org_credit_code, medicare_org_code, grade)
VALUES (100001, 'CXH001', '澄心市第一人民医院', '12320000466000001X', 'H32010200001', '三级甲等')
ON CONFLICT (id) DO NOTHING;

INSERT INTO identity.campus (id, hospital_id, campus_code, campus_name, address, is_main, is_enabled) VALUES
(101, 100001, 'MAIN',  '主院区（总部）', '澄心大道 188 号', 1, 1),
(102, 100001, 'EAST',  '东院区（新院）', '东城高新路 66 号', 0, 1),
(103, 100001, 'SOUTH', '城南院区',       '城南康健路 12 号', 0, 1)
ON CONFLICT (id) DO NOTHING;

-- 2. 跨院区科室与病区
INSERT INTO identity.department (id, campus_id, parent_id, dept_code, dept_name, std_dept_code, dept_type, pinyin_code) VALUES
(1001, 101, 0, 'M_INFO',    '信息科',           'A99', 12, 'XXK'),
(1002, 101, 0, 'M_OP_CARD', '心内科门诊',       'A03.03', 1, 'XNKMZ'),
(1003, 101, 0, 'M_WD_CARD', '心内科一病区',     'A03.03', 3, 'XNKYBQ'),
(1004, 101, 0, 'M_OP_PHA',  '主院区门诊药房',   'A50', 7, 'ZYQMZYF'),
(1005, 101, 0, 'M_BILL',    '主院区收费结算处', 'A90', 11, 'ZYQSFJSC'),
(1006, 101, 0, 'M_LIS',     '医学检验科',       'A35', 4, 'YXJYK'),
(1007, 101, 0, 'M_PACS',    '医学影像科',       'A32', 5, 'YXYXK'),
(2001, 102, 0, 'E_OP_CARD', '东院心内科门诊',   'A03.03', 1, 'DYXNKMZ'),
(2002, 102, 0, 'E_WD_CARD', '东院心内科病区',   'A03.03', 3, 'DYXNKBQ'),
(2003, 102, 0, 'E_OP_PHA',  '东院门诊药房',     'A50', 7, 'DYMZYF')
ON CONFLICT (id) DO NOTHING;

-- 3. 岗位角色（含等保三员分立角色）
INSERT INTO identity.role (id, role_code, role_name, role_category) VALUES
(2001, 'SYS_ADMIN',   '系统管理员',     2),
(2002, 'SEC_ADMIN',   '安全管理员',     3),
(2003, 'AUDIT_ADMIN', '审计管理员',     4),
(2004, 'OP_DOCTOR',   '门诊医生',       1),
(2005, 'WARD_NURSE',  '病区护士',       1),
(2006, 'PHARMACIST',  '药房药师',       1),
(2007, 'CASHIER',     '挂号收费员',     1),
(2008, 'LAB_TECH',    '检验技师',       1),
(2009, 'RAD_DOCTOR',  '影像诊断医师',   1)
ON CONFLICT (id) DO NOTHING;

-- 4. 权限点字典
INSERT INTO identity.permission (id, perm_code, perm_name, module_name, sort_no) VALUES
(3001, 'rbac.manage',      '角色与单账号权限管理', '系统管理', 10),
(3002, 'dict.view',        '基础字典检索与同步',   '主数据',   20),
(3003, 'op.reg',           '门诊挂号与患者建档',   '门诊服务', 30),
(3004, 'op.doctor',        '门诊医生接诊与开方',   '门诊临床', 40),
(3005, 'ip.nurse',         '病区护士床位卡与执行', '住院护理', 50),
(3006, 'emr.write',        '结构化电子病历书写',   '电子病历', 60),
(3007, 'lis.audit',        '检验审核与室内质控',   '检验LIS',  70),
(3008, 'pacs.diagnose',    'PACS阅片与影像报告',   '影像PACS', 80),
(3009, 'pharmacy.dispense','药房发药与退药管理',   '药房药库', 90),
(3010, 'finance.billing',  '收费结算与日结稽核',   '财务结算', 100),
(3011, 'pki.sign',         'SM2 电子签名与验签',   '安全PKI',  110),
(3012, 'audit.view',       '安全审计与哈希链验真', '等保审计', 120),
(3013, 'bi.dashboard',     '院长运营驾驶舱',       '运营分析', 130)
ON CONFLICT (id) DO NOTHING;

-- 角色默认权限映射
INSERT INTO identity.role_permission (id, role_id, perm_code) VALUES
(3101, 2001, 'rbac.manage'), (3102, 2001, 'dict.view'), (3103, 2001, 'op.reg'),
(3104, 2001, 'op.doctor'),   (3105, 2001, 'ip.nurse'),  (3106, 2001, 'emr.write'),
(3107, 2001, 'lis.audit'),   (3108, 2001, 'pacs.diagnose'), (3109, 2001, 'pharmacy.dispense'),
(3110, 2001, 'finance.billing'), (3111, 2001, 'pki.sign'), (3112, 2001, 'audit.view'),
(3113, 2001, 'bi.dashboard'),
(3120, 2004, 'dict.view'), (3121, 2004, 'op.doctor'), (3122, 2004, 'emr.write'), (3123, 2004, 'pki.sign'),
(3130, 2005, 'dict.view'), (3131, 2005, 'ip.nurse'),  (3132, 2005, 'pki.sign'),
(3140, 2006, 'dict.view'), (3141, 2006, 'pharmacy.dispense'),
(3150, 2007, 'dict.view'), (3151, 2007, 'op.reg'),    (3152, 2007, 'finance.billing'),
(3160, 2008, 'dict.view'), (3161, 2008, 'lis.audit'), (3162, 2008, 'pki.sign'),
(3170, 2009, 'dict.view'), (3171, 2009, 'pacs.diagnose'), (3172, 2009, 'pki.sign')
ON CONFLICT (id) DO NOTHING;

-- 5. 演示员工（SHA256("HIS_SALT_2026:Admin@123") = 2d1d226e812399918432b323b421265001614b9b49263865e8800547194b407d? 由程序校验支持 SHA256）
-- 使用 PostgreSQL 内置 sha256 计算确保 100% 与 PasswordHasher 一致
INSERT INTO identity.staff (id, emp_no, username, password_hash, real_name, practice_cert_no, title_level, prescribe_right, antibiotic_level, narcotic_right) VALUES
(4001, 'E0001', 'admin',     encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '系统管理员', 'ADM-0001', 9, 1, 3, 1),
(4002, 'E1001', 'doc01',     encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '张明',       '110320100012345', 4, 1, 3, 1),
(4003, 'E2001', 'nurse01',   encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '陈静',       '202032000067890', 5, 0, 0, 0),
(4004, 'E3001', 'cashier01', encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '王芳',       NULL,              9, 0, 0, 0),
(4005, 'E4001', 'pha01',     encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '李药师',     'PH320001122',     6, 0, 0, 0),
(4006, 'E5001', 'lis01',     encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '周敏',       'LIS32000991',     7, 0, 0, 0),
(4007, 'E6001', 'pacs01',    encode(sha256('HIS_SALT_2026:Admin@123'::bytea), 'hex'), '赵影像',     'RAD32000881',     3, 0, 0, 0)
ON CONFLICT (id) DO NOTHING;

-- 员工跨院区/多科室作用域（doc01 同时在主院区与东院区出诊！）
INSERT INTO identity.staff_scope (id, staff_id, campus_id, dept_id, role_id, is_default) VALUES
(4101, 4001, 101, 1001, 2001, 1),
(4102, 4001, 102, 2001, 2001, 0),
(4103, 4002, 101, 1002, 2004, 1),
(4104, 4002, 102, 2001, 2004, 0),
(4105, 4003, 101, 1003, 2005, 1),
(4106, 4004, 101, 1005, 2007, 1),
(4107, 4005, 101, 1004, 2006, 1),
(4108, 4006, 101, 1006, 2008, 1),
(4109, 4007, 101, 1007, 2009, 1)
ON CONFLICT (id) DO NOTHING;

-- 6. 全院统一收费项目与字典（预留国家医保贯标编码）
INSERT INTO masterdata.charge_item (id, item_code, item_name, item_category, fee_class_code, medicare_std_code, medicare_fee_grade, spec, unit, unit_price, default_exec_dept_id, pinyin_code, wubi_code, dict_version) VALUES
(5001, 'REG001', '三级医院普通门诊诊查费',   10, 'ZCF', '110200001', 1, '次',           '次',  18.0000, 1002, 'SJYYPTMZZCF', 'DYK', 1),
(5002, 'REG002', '主任医师专家诊查费',       10, 'ZCF', '110200004', 1, '次',           '次',  35.0000, 1002, 'ZRYXZJZCF',   'YGK', 1),
(5003, 'DRG001', '阿司匹林肠溶片',            1, 'XYF', 'XA01AC001001', 1, '100mg×30片/盒', '盒',  15.6000, 1004, 'ASPLCRP',     'BAQ', 1),
(5004, 'DRG002', '阿托伐他汀钙片（立普妥）',  1, 'XYF', 'XC10AA050001', 2, '20mg×7片/盒',   '盒',  29.6000, 1004, 'ATFTTGP',     'BRW', 1),
(5005, 'DRG003', '琥珀酸美托洛尔缓释片',      1, 'XYF', 'XC07AB020002', 1, '47.5mg×7片/盒', '盒',  21.4000, 1004, 'HPSMTLEHSP',  'GGS', 1),
(5006, 'DRG004', '阿莫西林胶囊',              1, 'XYF', 'XJ01CA040001', 1, '0.5g×24粒/盒',  '盒',  18.5000, 1004, 'AMXLJN',      'BAS', 1),
(5007, 'LAB001', '血常规五分类（静脉血）',    5, 'JYF', '250101015',    1, '项',           '项',  25.0000, 1006, 'XCGWFL',      'TIX', 1),
(5008, 'LAB002', '超敏肌钙蛋白 I (hs-cTnI)',  5, 'JYF', '250304012',    2, '项',           '项',  95.0000, 1006, 'CMJGDBI',     'FQE', 1),
(5009, 'RIS001', '胸部 CT 薄层平扫（64排）',  4, 'JCF', '210101001',    2, '部位',         '部位',240.0000, 1007, 'XBCTBCPS',    'EUY', 1),
(5010, 'MAT001', '药物洗脱冠状动脉支架（UDI）',8, 'CLF', 'C020101001001',2, '套',           '套', 780.0000, 1003, 'YWXTGZDMZJ',  'AWT', 1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO masterdata.icd_diagnosis (id, icd_code, diag_name, medicare_diag_code, diag_type, pinyin_code, dict_version) VALUES
(5101, 'I20.000', '不稳定型心绞痛',         'I20.000', 1, 'BWDXXJT', 1),
(5102, 'I10.x00', '原发性高血压',           'I10.x00', 1, 'YFXGXY',  1),
(5103, 'J06.900', '急性上呼吸道感染',       'J06.900', 1, 'JXSHXDGR',1),
(5104, 'R91.x01', '肺部磨玻璃结节待查',     'R91.x01', 1, 'FBMBJJDC',1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO masterdata.dict_version (dict_name, current_version) VALUES
('charge_item', 1),
('icd_diagnosis', 1),
('dict_item', 1)
ON CONFLICT (dict_name) DO NOTHING;

-- 7. 演示危急值闭环数据（供客户端顶栏实时弹窗演示）
INSERT INTO orders.critical_value_alert
(id, campus_id, source_type, patient_id, patient_name, visit_type, visit_id, dept_id, ward_name, bed_no, item_name, result_value, alert_desc, reporter_id, status)
VALUES
(6001, 101, 1, 900001, '陈建华', 2, 800001, 1003, '心内科一病区', '02床', '血清钾 K+', '6.42 mmol/L ↑↑', '危急高值（参考上限 5.3，危急阈值 ≥ 6.0），请立即临床处置并回写病程', 4006, 0)
ON CONFLICT (id) DO NOTHING;

-- 8. 初始创世审计记录（SM3 哈希链起点）
INSERT INTO audit.security_audit_log
(id, trace_id, campus_id, staff_id, dept_id, terminal_id, client_ip, action_type, target_schema, target_table, target_id, after_json, prev_hash, record_hash)
VALUES
(7001, 'GENESIS-V21', 101, 4001, 1001, 'SERVER-INIT', '127.0.0.1', 'SYSTEM_INIT', 'audit', 'security_audit_log', 7001,
 '{"version":"2.1.0","note":"澄心 HIS v2.1 创世审计链起点"}'::jsonb,
 '0000000000000000000000000000000000000000000000000000000000000000',
 '0000000000000000000000000000000000000000000000000000000000000001')
ON CONFLICT (id) DO NOTHING;
