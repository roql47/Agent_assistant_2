"""
AWS DynamoDB를 사용한 데이터베이스 모델 정의
부서 및 캘린더 이벤트 데이터를 DynamoDB로 관리합니다.
"""

import boto3
import uuid
from datetime import datetime
from typing import List, Dict, Optional
import os
from decimal import Decimal


class DynamoDBDatabase:
    """AWS DynamoDB 연결 및 설정 관리"""
    
    def __init__(self):
        # AWS 환경 설정
        self.region = os.environ.get('AWS_REGION', 'ap-northeast-2')
        self.dynamodb = boto3.resource('dynamodb', region_name=self.region)
        
        # 테이블 이름
        self.departments_table_name = os.environ.get('DEPARTMENTS_TABLE', 'departments')
        self.events_table_name = os.environ.get('EVENTS_TABLE', 'events')
        
        # 테이블 참조
        self.departments_table = self.dynamodb.Table(self.departments_table_name)
        self.events_table = self.dynamodb.Table(self.events_table_name)
    
    def create_tables(self):
        """DynamoDB 테이블 생성 (최초 1회만)"""
        try:
            # 부서 테이블
            self.dynamodb.create_table(
                TableName=self.departments_table_name,
                KeySchema=[
                    {'AttributeName': 'id', 'KeyType': 'HASH'}  # Partition Key
                ],
                AttributeDefinitions=[
                    {'AttributeName': 'id', 'AttributeType': 'S'},
                    {'AttributeName': 'name', 'AttributeType': 'S'}
                ],
                GlobalSecondaryIndexes=[
                    {
                        'IndexName': 'name-index',
                        'KeySchema': [
                            {'AttributeName': 'name', 'KeyType': 'HASH'}
                        ],
                        'Projection': {'ProjectionType': 'ALL'},
                        'ProvisionedThroughput': {
                            'ReadCapacityUnits': 5,
                            'WriteCapacityUnits': 5
                        }
                    }
                ],
                ProvisionedThroughput={
                    'ReadCapacityUnits': 10,
                    'WriteCapacityUnits': 10
                }
            )
            print(f"✓ {self.departments_table_name} 테이블이 생성되었습니다.")
            
            # 이벤트 테이블
            self.dynamodb.create_table(
                TableName=self.events_table_name,
                KeySchema=[
                    {'AttributeName': 'id', 'KeyType': 'HASH'},  # Partition Key
                    {'AttributeName': 'department_id', 'KeyType': 'RANGE'}  # Sort Key
                ],
                AttributeDefinitions=[
                    {'AttributeName': 'id', 'AttributeType': 'S'},
                    {'AttributeName': 'department_id', 'AttributeType': 'S'},
                    {'AttributeName': 'event_date', 'AttributeType': 'S'}
                ],
                GlobalSecondaryIndexes=[
                    {
                        'IndexName': 'department-date-index',
                        'KeySchema': [
                            {'AttributeName': 'department_id', 'KeyType': 'HASH'},
                            {'AttributeName': 'event_date', 'KeyType': 'RANGE'}
                        ],
                        'Projection': {'ProjectionType': 'ALL'},
                        'ProvisionedThroughput': {
                            'ReadCapacityUnits': 10,
                            'WriteCapacityUnits': 10
                        }
                    }
                ],
                ProvisionedThroughput={
                    'ReadCapacityUnits': 10,
                    'WriteCapacityUnits': 10
                }
            )
            print(f"✓ {self.events_table_name} 테이블이 생성되었습니다.")
        except self.dynamodb.meta.client.exceptions.ResourceInUseException:
            print("✓ 테이블이 이미 존재합니다.")
    
    def get_departments_table(self):
        return self.departments_table
    
    def get_events_table(self):
        return self.events_table


class Department:
    """AWS DynamoDB 기반 부서 모델"""
    
    def __init__(self, db: DynamoDBDatabase):
        self.db = db
        self.table = db.get_departments_table()
    
    def create(self, name: str, description: str = "", access_code: str = "") -> Optional[str]:
        """새 부서 생성"""
        try:
            department_id = str(uuid.uuid4())
            
            item = {
                'id': department_id,
                'name': name,
                'description': description,
                'access_code': access_code,  # 권한 코드 추가
                'created_at': datetime.utcnow().isoformat(),
                'updated_at': datetime.utcnow().isoformat()
            }
            
            # 중복 확인
            response = self.table.scan(
                FilterExpression='#name = :name',
                ExpressionAttributeNames={'#name': 'name'},
                ExpressionAttributeValues={':name': name}
            )
            
            if response.get('Items'):
                return None  # 중복된 부서명
            
            self.table.put_item(Item=item)
            return department_id
        except Exception as e:
            print(f"부서 생성 오류: {e}")
            return None
    
    def get_all(self) -> List[Dict]:
        """모든 부서 조회"""
        try:
            response = self.table.scan()
            items = response.get('Items', [])
            
            # Decimal을 int로 변환
            for item in items:
                self._convert_decimal(item)
            
            return sorted(items, key=lambda x: x.get('name', ''))
        except Exception as e:
            print(f"부서 조회 오류: {e}")
            return []
    
    def get_by_id(self, department_id: str) -> Optional[Dict]:
        """ID로 부서 조회"""
        try:
            response = self.table.get_item(Key={'id': department_id})
            item = response.get('Item')
            if item:
                self._convert_decimal(item)
            return item
        except Exception as e:
            print(f"부서 조회 오류: {e}")
            return None
    
    def delete(self, department_id: str) -> bool:
        """부서 삭제"""
        try:
            self.table.delete_item(Key={'id': department_id})
            return True
        except Exception as e:
            print(f"부서 삭제 오류: {e}")
            return False
    
    @staticmethod
    def _convert_decimal(obj):
        """Decimal 값을 int 또는 float로 변환"""
        if isinstance(obj, dict):
            for k, v in obj.items():
                if isinstance(v, Decimal):
                    obj[k] = int(v) if v % 1 == 0 else float(v)
                elif isinstance(v, dict):
                    Department._convert_decimal(v)
                elif isinstance(v, list):
                    for item in v:
                        if isinstance(item, dict):
                            Department._convert_decimal(item)


class Event:
    """AWS DynamoDB 기반 캘린더 이벤트 모델"""
    
    def __init__(self, db: DynamoDBDatabase):
        self.db = db
        self.table = db.get_events_table()
    
    def create(self, department_id: str, event_date: str, title: str,
               description: str = "", time: str = "", url: str = "") -> Optional[str]:
        """새 이벤트 생성"""
        try:
            event_id = str(uuid.uuid4())
            
            item = {
                'id': event_id,
                'department_id': department_id,
                'event_date': event_date,
                'title': title,
                'description': description,
                'time': time,
                'url': url,
                'created_at': datetime.utcnow().isoformat(),
                'last_modified': datetime.utcnow().isoformat()
            }
            
            self.table.put_item(Item=item)
            return event_id
        except Exception as e:
            print(f"이벤트 생성 오류: {e}")
            return None
    
    def get_by_department(self, department_id: str) -> List[Dict]:
        """부서별 모든 이벤트 조회"""
        try:
            response = self.table.query(
                IndexName='department-date-index',
                KeyConditionExpression='department_id = :dept_id',
                ExpressionAttributeValues={':dept_id': department_id}
            )
            
            items = response.get('Items', [])
            
            # Decimal 변환
            for item in items:
                Event._convert_decimal(item)
            
            return sorted(items, key=lambda x: (x.get('event_date', ''), x.get('time', '')))
        except Exception as e:
            print(f"이벤트 조회 오류: {e}")
            return []
    
    def get_by_id(self, event_id: str) -> Optional[Dict]:
        """ID로 이벤트 조회"""
        try:
            # DynamoDB에서 GSI를 사용하여 id로만 검색
            response = self.table.scan(
                FilterExpression='id = :event_id',
                ExpressionAttributeValues={':event_id': event_id}
            )
            
            items = response.get('Items', [])
            if items:
                Event._convert_decimal(items[0])
                return items[0]
            return None
        except Exception as e:
            print(f"이벤트 조회 오류: {e}")
            return None
    
    def update(self, event_id: str, title: str = None, description: str = None,
               time: str = None, url: str = None, event_date: str = None) -> bool:
        """이벤트 수정"""
        try:
            # 먼저 이벤트 조회
            event = self.get_by_id(event_id)
            if not event:
                return False
            
            # 업데이트할 속성 준비
            update_expression_parts = []
            expression_attribute_values = {}
            
            if title is not None:
                update_expression_parts.append('title = :title')
                expression_attribute_values[':title'] = title
            if description is not None:
                update_expression_parts.append('description = :description')
                expression_attribute_values[':description'] = description
            if time is not None:
                update_expression_parts.append('time_val = :time')
                expression_attribute_values[':time'] = time
            if url is not None:
                update_expression_parts.append('url = :url')
                expression_attribute_values[':url'] = url
            if event_date is not None:
                update_expression_parts.append('event_date = :event_date')
                expression_attribute_values[':event_date'] = event_date
            
            if not update_expression_parts:
                return False
            
            update_expression_parts.append('last_modified = :last_modified')
            expression_attribute_values[':last_modified'] = datetime.utcnow().isoformat()
            
            # 업데이트 실행
            self.table.update_item(
                Key={'id': event_id, 'department_id': event['department_id']},
                UpdateExpression='SET ' + ', '.join(update_expression_parts),
                ExpressionAttributeValues=expression_attribute_values
            )
            return True
        except Exception as e:
            print(f"이벤트 수정 오류: {e}")
            return False
    
    def delete(self, event_id: str) -> bool:
        """이벤트 삭제"""
        try:
            # 먼저 이벤트 조회
            event = self.get_by_id(event_id)
            if not event:
                return False
            
            self.table.delete_item(
                Key={'id': event_id, 'department_id': event['department_id']}
            )
            return True
        except Exception as e:
            print(f"이벤트 삭제 오류: {e}")
            return False
    
    def get_by_date_range(self, department_id: str, start_date: str, end_date: str) -> List[Dict]:
        """날짜 범위로 이벤트 조회"""
        try:
            response = self.table.query(
                IndexName='department-date-index',
                KeyConditionExpression='department_id = :dept_id AND event_date BETWEEN :start AND :end',
                ExpressionAttributeValues={
                    ':dept_id': department_id,
                    ':start': start_date,
                    ':end': end_date
                }
            )
            
            items = response.get('Items', [])
            
            # Decimal 변환
            for item in items:
                Event._convert_decimal(item)
            
            return sorted(items, key=lambda x: (x.get('event_date', ''), x.get('time', '')))
        except Exception as e:
            print(f"이벤트 날짜 범위 조회 오류: {e}")
            return []
    
    @staticmethod
    def _convert_decimal(obj):
        """Decimal 값을 int 또는 float로 변환"""
        if isinstance(obj, dict):
            for k, v in obj.items():
                if isinstance(v, Decimal):
                    obj[k] = int(v) if v % 1 == 0 else float(v)
                elif isinstance(v, dict):
                    Event._convert_decimal(v)
                elif isinstance(v, list):
                    for item in v:
                        if isinstance(item, dict):
                            Event._convert_decimal(item)


class Guideline:
    """부서별 지침 관리 모델 (로컬 JSON 파일 기반)"""
    
    def __init__(self, db):
        self.db = db
        # guidelines 디렉토리 경로
        self.guidelines_dir = db.get_guidelines_dir()
        self.guidelines_dir.mkdir(exist_ok=True)
        # 첨부 파일 저장 디렉토리
        self.files_dir = self.guidelines_dir / "files"
        self.files_dir.mkdir(exist_ok=True)
    
    def _get_guideline_file(self, department_id: str):
        """부서별 지침 파일 경로"""
        from pathlib import Path
        return Path(self.guidelines_dir) / f"{department_id}.json"
    
    def _save_attached_file(self, department_id: str, file_data: Dict) -> Optional[str]:
        """첨부 파일을 디스크에 저장하고 경로 반환"""
        try:
            import base64
            from datetime import datetime
            
            # base64 데이터 디코딩
            file_bytes = base64.b64decode(file_data['data'])
            
            # 파일명 생성 (department_id_timestamp_filename)
            timestamp = datetime.now().strftime('%Y%m%d_%H%M%S')
            filename = f"{department_id}_{timestamp}_{file_data['file_name']}"
            file_path = self.files_dir / filename
            
            # 파일 저장
            with open(file_path, 'wb') as f:
                f.write(file_bytes)
            
            # 상대 경로 반환
            return f"files/{filename}"
        except Exception as e:
            print(f"파일 저장 오류: {e}")
            return None
    
    def _delete_attached_files(self, department_id: str):
        """부서의 첨부 파일들을 삭제"""
        try:
            # 해당 부서의 파일들 찾기
            pattern = f"{department_id}_*"
            for file_path in self.files_dir.glob(pattern):
                file_path.unlink()
                print(f"첨부 파일 삭제: {file_path.name}")
        except Exception as e:
            print(f"첨부 파일 삭제 오류: {e}")
    
    def create_or_update(self, department_id: str, department_name: str, guidelines: str, attached_files: Optional[List[Dict]] = None) -> bool:
        """지침 생성 또는 업데이트"""
        try:
            import json
            
            guideline_file = self._get_guideline_file(department_id)
            
            # 첨부 파일 처리: base64 데이터를 파일로 저장하고 경로만 저장
            file_paths = []
            if attached_files:
                for file_data in attached_files:
                    # base64 데이터가 있으면 파일로 저장
                    if 'data' in file_data and file_data['data']:
                        file_path = self._save_attached_file(department_id, file_data)
                        if file_path:
                            file_paths.append({
                                'file_name': file_data['file_name'],
                                'media_type': file_data['media_type'],
                                'file_path': file_path,
                                'size': file_data.get('size', 0)
                            })
                    # 이미 경로만 있는 경우 (기존 파일)
                    elif 'file_path' in file_data:
                        file_paths.append(file_data)
            
            # 기존 데이터가 있으면 불러오기
            if guideline_file.exists():
                with open(guideline_file, 'r', encoding='utf-8') as f:
                    data = json.load(f)
                
                # 기존 파일들 삭제 (새로운 파일로 교체)
                if attached_files is not None and data.get('attached_files'):
                    self._delete_attached_files(department_id)
                
                data['guidelines'] = guidelines
                data['department_name'] = department_name
                data['updated_at'] = datetime.utcnow().isoformat()
                # attached_files가 제공되면 업데이트
                if attached_files is not None:
                    data['attached_files'] = file_paths
            else:
                # 새로운 지침 생성
                data = {
                    'department_id': department_id,
                    'department_name': department_name,
                    'guidelines': guidelines,
                    'attached_files': file_paths,
                    'created_at': datetime.utcnow().isoformat(),
                    'updated_at': datetime.utcnow().isoformat()
                }
            
            # 파일에 저장
            with open(guideline_file, 'w', encoding='utf-8') as f:
                json.dump(data, f, ensure_ascii=False, indent=2)
            
            return True
        except Exception as e:
            print(f"지침 저장 오류: {e}")
            return False
    
    def get_by_department(self, department_id: str) -> Optional[Dict]:
        """부서별 지침 조회"""
        try:
            import json
            
            guideline_file = self._get_guideline_file(department_id)
            
            if not guideline_file.exists():
                return None
            
            with open(guideline_file, 'r', encoding='utf-8') as f:
                return json.load(f)
        except Exception as e:
            print(f"지침 조회 오류: {e}")
            return None
    
    def delete(self, department_id: str) -> bool:
        """지침 삭제"""
        try:
            guideline_file = self._get_guideline_file(department_id)
            
            # 첨부 파일도 함께 삭제
            self._delete_attached_files(department_id)
            
            if guideline_file.exists():
                guideline_file.unlink()
                return True
            return False
        except Exception as e:
            print(f"지침 삭제 오류: {e}")
            return False
    
    def get_all(self) -> List[Dict]:
        """모든 지침 조회"""
        try:
            import json
            from pathlib import Path
            
            guidelines = []
            guidelines_dir = Path(self.guidelines_dir)
            
            for guideline_file in guidelines_dir.glob("*.json"):
                with open(guideline_file, 'r', encoding='utf-8') as f:
                    guidelines.append(json.load(f))
            
            return sorted(guidelines, key=lambda x: x.get('department_name', ''))
        except Exception as e:
            print(f"전체 지침 조회 오류: {e}")
            return []


# 하위 호환성을 위한 별칭
Database = DynamoDBDatabase


# 로컬 테스트 모드 지원
def get_database(mode: str = None):
    """
    데이터베이스 인스턴스 생성
    
    Args:
        mode: 'local' (로컬 JSON 파일) 또는 'aws' (AWS DynamoDB)
              None이면 환경 변수 확인
    
    Returns:
        DynamoDBDatabase 또는 LocalDynamoDBDatabase 인스턴스
    """
    if mode is None:
        mode = os.environ.get('DB_MODE', 'local').lower()
    
    if mode == 'local':
        from local_nosql import LocalDynamoDBDatabase
        data_dir = os.environ.get('LOCAL_DATA_DIR', 'data')
        return LocalDynamoDBDatabase(data_dir)
    elif mode == 'aws':
        return DynamoDBDatabase()
    else:
        raise ValueError(f"Unknown database mode: {mode}. Use 'local' or 'aws'")

