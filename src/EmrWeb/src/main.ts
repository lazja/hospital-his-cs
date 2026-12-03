// ============================================================================
// 文件职责：结构化电子病历 (EMR) 编辑器前端入口 (基于 @hufe921/canvas-editor)
// 作用说明：
//   1. 使用 Canvas 矢量排版引擎渲染类 Word 的医疗入院记录（严格 A4 分页、页眉页脚）；
//   2. 使用 CONTROL 控件定义结构化医疗数据元（患者姓名、性别下拉、住院号、主诉、现病史、初步诊断），
//      便于后续自动提取存入 PostgreSQL 的 emr_document.structured_fields；
//   3. 通过 window.hisEmrBridge 暴露给外层 Avalonia WebView 宿主，实现 C# 与 JS 双向读写病历。
// ============================================================================
import Editor, { ControlType, ElementType } from '@hufe921/canvas-editor';

// 获取页面上的病历画布挂载节点
const container = document.querySelector<HTMLDivElement>('#emr-canvas')!;

// 初始化 Canvas 电子病历编辑器实例（传入页眉、正文结构化元素、页脚和纸张边距）
const instance = new Editor(
  container,
  {
    // 页眉：每页顶部自动重复显示医院标题
    header: [
      { value: '二级综合医院  住院入院记录', size: 18, bold: true }
    ],
    // 正文：混排固定文字与医疗结构化控件（conceptId 对应数据库数据元编码）
    main: [
      { value: '姓名：' },
      {
        type: ElementType.CONTROL,
        value: '',
        control: { type: ControlType.TEXT, conceptId: 'patient_name', placeholder: '患者姓名', value: [{ value: '张三' }] }
      },
      { value: '    性别：' },
      {
        type: ElementType.CONTROL,
        value: '',
        control: {
          type: ControlType.SELECT, // 下拉单选控件，防止手工输入不规范
          conceptId: 'gender',
          code: '1',
          valueSets: [
            { value: '男', code: '1' },
            { value: '女', code: '2' }
          ]
        }
      },
      { value: '    住院号：' },
      {
        type: ElementType.CONTROL,
        value: '',
        control: { type: ControlType.TEXT, conceptId: 'admission_no', placeholder: '住院号', value: [{ value: 'IP20261202001' }] }
      },
      { value: '\n\n主诉：', bold: true },
      {
        type: ElementType.CONTROL,
        value: '',
        control: { type: ControlType.TEXT, conceptId: 'chief_complaint', placeholder: '请输入主诉及持续时间' }
      },
      { value: '\n\n现病史：', bold: true },
      {
        type: ElementType.CONTROL,
        value: '',
        control: { type: ControlType.TEXT, conceptId: 'present_illness', placeholder: '请描述起病情况、主要症状及诊治经过' }
      },
      { value: '\n\n初步诊断：', bold: true },
      {
        type: ElementType.CONTROL,
        value: '',
        control: { type: ControlType.TEXT, conceptId: 'initial_diagnosis', placeholder: '支持与 HIS ICD-10 诊断双向同步' }
      }
    ],
    // 页脚：自动计算当前页码与总页数
    footer: [
      { value: '第 {pageNo} 页 / 共 {pageCount} 页', size: 10 }
    ]
  },
  {
    margins: [80, 90, 80, 90], // 上右下左页边距（像素）
    pageMode: 'paging' as any  // 分页模式（所见即所得，确保打印排版完全一致）
  }
);

// 暴露给 Avalonia 跨平台 WebView 宿主的 JS 桥接对象
// 后续 C# 代码通过 ExecuteScriptAsync("window.hisEmrBridge.getDocumentJson()") 即可保存病历到后端
(window as any).hisEmrBridge = {
  /** 读取当前病历的完整结构化 JSON 字符串 */
  getDocumentJson: () => JSON.stringify(instance.command.getValue()),
  /** 从后端加载已有病历 JSON 并渲染到编辑器画布 */
  setDocumentJson: (jsonStr: string) => {
    const parsed = JSON.parse(jsonStr);
    instance.command.executeSetValue(parsed.data ?? parsed);
  },
  /** 触发矢量病历打印（支持后续扩展病程续打） */
  printDocument: () => instance.command.executePrint()
};

// 演示工具栏按钮：导出结构化 JSON 到浏览器控制台
document.querySelector('#btn-export')?.addEventListener('click', () => {
  const data = instance.command.getValue();
  console.log('[EMR JSON]', data);
  const status = document.querySelector('#status');
  if (status) status.textContent = `已导出结构化 JSON（节点数: ${data.data.main.length}）`;
});

// 演示工具栏按钮：调用浏览器/WebView 矢量打印预览
document.querySelector('#btn-print')?.addEventListener('click', () => {
  instance.command.executePrint();
});
