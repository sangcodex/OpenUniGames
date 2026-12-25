"""Room programmes for the two SCUT paper campuses, in walkable order.

The public library floor guides inform the libraries. Other rooms and activity
venues are fictional exhibits for the game, not real access instructions.
"""

TOWN = {
    'Library': '展览厅与自习区|总服务台与借还区|自然科学与工业技术|社科与文学艺术|中外文报刊阅览|学位论文与西文书库|学习共享空间|学术报告厅',
    'Music': '音乐厅与钢琴舞台|楼座与乐谱廊|合奏排练室',
    'Forum': '学术讲堂|同声传译席|报告准备室',
    'B1': '设计工坊|产品模型室|材料样本库|开放评图室|毕业设计展',
    'B2': '创意工坊|基础制图室|模型展廊|小组研讨室|作品档案室',
    'B5': '电子工坊|信号实验室|控制台演示|开源作品展',
    'B8': '公共课堂|计算机教室|讨论教室|自习区',
    'A1': '阶梯教室|板书教室|多媒体教室|临湖自习室',
    'A2': '公共教室|小组研讨室|投影教室|考试自习室',
    'A3': '创作教室|制图教室|数字工作室|课程作业展',
    'A4': '多媒体课室|公共课堂|学习共享区|琴湖阅览室',
    'A5': '讨论教室|外语课堂|案例研讨室|窗边自习室',
    'B9': '制图室|制模工坊|模型陈列室|研讨室|开放评图室',
    'B10': '公共课堂|数字教室|研讨教室|开放自习区|学生作品展',
    'Renhou': '青砖院落与乡土展厅|檐下木构展廊',
    'E1': '研究生公共客厅|自习区|宿舍样板间|共享茶水间|宿舍样板间|论文研讨室|琴湖书房',
    'GradYard': '公共休息厅|研习桌|宿舍样板间|共享茶水间|论文自习室',
    'Arena': '木地板球场|二层观众席',
    'Center': '学生社区前台|社团活动室|志愿服务站',
    'Meal1': '肠粉与云吞面|早茶档|临窗小炒',
    'Meal2': '烧味与汤粉|点心与糖水|围桌聚餐区',
    'Clinic': '门诊候诊厅|健康教育展廊|讲座教室',
    'C7': '宿舍公共厅|公共书桌|宿舍样板间|生活交流室|晚自习室',
}

INTERNATIONAL = {
    'Stacks': '古籍展厅与报告厅|服务台与新书区|自然科学与阶梯阅览|社科与国际特藏|研讨与体验中心',
    'Core': '师生服务大厅|一站式咨询|社团共享客厅|临湖交流廊',
    'D3': '公共实验大厅|基础电学实验室|光学演示室|仪器工坊|圆窗观测廊',
    'F3': '公共教学大厅|阶梯教室|多媒体教室|案例研讨室|开放自习室',
    'F3Study': '研讨教室|翻译课堂|小组教室|自习区',
    'Forum': '报告厅|楼座与会务厅',
    'D1': '明真阁|机械设计室|机器人工作室|智能工程展厅|屋顶花园',
    'C1': '显微观察室|影像展示室|仪器示教室|研讨室|医学设计展',
    'C3': '数据展示厅|计算教室|机房展廊|可视化工坊',
    'B1a': '船模工作室|海洋测绘室|海洋工程展|海报研讨厅',
    'B1c': '未来课堂|设计工坊|编程实验室|研究成果展',
    'Arena': '室内球场|看台与记分台',
    'A5': '校园服务前台|失物招领处|便民活动室',
    'Health': '门诊候诊厅|科普展廊|健康讲座厅',
    'Cheng': '铭诚书房|开放书架|书院客厅|宿舍样板间|讨论教室',
    'De': '峻德书房|书院交流室|宿舍样板间|开放书架|窗边自习区',
    'D5Dining': '学生食堂|点心与风味档',
    'Create': '纸翼试飞工坊|圆庭与共享展台|原型制作室|路演厅与连廊',
    'Cafe': '湖边小店|观湖茶座',
    'F5c': '共享自习室|研讨室|宿舍样板间|茶水间|研习书房',
}

# Interior type per level. Repeated uses receive different desk plans, materials
# and small possessions. Extra flights in D1 reach a guarded open roof.
TOWN_USE = {
    'Library': 'exhibition desk stacks arts periodicals stacks share auditorium',
    'Music': 'concert gallery orchestra', 'Forum': 'auditorium gallery share',
    'B1': 'design maker stacks share exhibit', 'B2': 'maker design exhibit share stacks',
    'B5': 'circuit circuit computer exhibit', 'B8': 'class computer share study',
    'A1': 'lecture class computer study', 'A2': 'class share computer study',
    'A3': 'design design computer exhibit', 'A4': 'computer class share study',
    'A5': 'share class share study', 'B9': 'design maker exhibit share design',
    'B10': 'class computer share study exhibit', 'Renhou': 'heritage timber',
    'E1': 'common study dorm cafe dorm share study', 'GradYard': 'common study dorm cafe study',
    'Arena': 'court stands', 'Center': 'desk common desk', 'Meal1': 'food tea food',
    'Meal2': 'food tea feast', 'Clinic': 'clinic exhibit class', 'C7': 'common study dorm common study',
}
INTERNATIONAL_USE = {
    'Stacks': 'exhibition services stacks rare share', 'Core': 'desk desk common cafe',
    'D3': 'circuit circuit optics maker exhibit', 'F3': 'class lecture computer share study',
    'F3Study': 'share class share study', 'Forum': 'auditorium gallery',
    'D1': 'stacks design robot exhibit garden', 'C1': 'scope exhibit scope share exhibit',
    'C3': 'computer computer server computer', 'B1a': 'boat design boat share',
    'B1c': 'class design computer exhibit', 'Arena': 'court stands', 'A5': 'desk desk common',
    'Health': 'clinic exhibit class', 'Cheng': 'stacks stacks common dorm share',
    'De': 'stacks common dorm stacks study', 'D5Dining': 'food tea',
    'Create': 'maker exhibit maker auditorium', 'Cafe': 'cafe cafe',
    'F5c': 'study share dorm cafe study',
}
