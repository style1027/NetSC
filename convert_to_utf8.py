import os
import chardet

# 创建一个日志记录函数
class Logger:
    def __init__(self, log_file="convert_to_utf8.log"):
        self.log_file = log_file
        # 打开日志文件，以追加模式写入
        self.file = open(self.log_file, 'a', encoding='utf-8')

    def __del__(self):
        self.file.close()

    def log(self, message):
        print(message)  # 打印到控制台
        self.file.write(message + "\n")  # 写入文件

def convert_to_utf8(file_path, logger, min_confidence=0.8):
    """检测并转换文件编码为 UTF-8"""
    with open(file_path, 'rb') as f:
        raw_data = f.read()

    # 优先检查是否已经是 UTF-8
    try:
        raw_data.decode('utf-8')
        logger.log(f"[✓] Skipped {file_path} (already UTF-8)")
        return
    except UnicodeDecodeError:
        pass

    # 检测文件编码
    result = chardet.detect(raw_data)
    detected_encoding = result['encoding']
    confidence = result.get('confidence', 0)

    # 准备候选编码列表（根据项目需要调整顺序）
    encodings_to_try = []
    if detected_encoding and confidence > min_confidence:
        encodings_to_try.append(detected_encoding)
    
    # 添加常见中文和其他可能的编码
    encodings_to_try += ['gb18030', 'gbk', 'big5', 'utf-16', 'latin1']

    # 去重并尝试解码
    content = None
    for encoding in list(dict.fromkeys(encodings_to_try)):
        if not encoding:
            continue
        try:
            content = raw_data.decode(encoding)
            logger.log(f"成功用 {encoding} 解码 {file_path}")
            break
        except UnicodeDecodeError:
            continue
        except LookupError:
            continue

    if not content:
        logger.log(f"[⚠] 无法解码 {file_path}，尝试用 chardet 检测和其他常见编码失败!")
        return

    # 写入 UTF-8 文件（保留原始换行符）
    try:
        with open(file_path, 'w', encoding='utf-8', newline='') as f:
            f.write(content)
        logger.log(f"[🔥] 成功转换 {file_path} 从 {encoding} 到 UTF-8")
    except Exception as e:
        logger.log(f"[⚠] 写入文件失败 {file_path}: {e}")

def process_directory(root_dir, logger):
    """遍历项目中的所有 .cs 文件"""
    for root, _, files in os.walk(root_dir):
        for file in files:
            if file.endswith('.cs'):
                file_path = os.path.join(root, file)
                logger.log(f"\nProcessing: {file_path}")
                convert_to_utf8(file_path, logger)

if __name__ == "__main__":
    # 初始化日志记录器
    logger = Logger()

    project_path = "."  # 当前目录
    process_directory(project_path, logger)
    logger.log("\n✅ 所有文件处理完成！")
    print("运行结束，日志已保存到 convert_to_utf8.log")